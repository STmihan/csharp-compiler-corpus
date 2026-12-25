// Registration in all its forms, scopes, and injection into constructors, methods, fields and properties.
using System;
using System.Collections.Generic;
using System.Linq;
using VContainer;

interface ILogger { void Write(string line); }
interface IWeapon { string Name { get; } }
interface IRepository<T> { string Describe(); }

sealed class Logger : ILogger, IDisposable
{
    public readonly List<string> Lines = new List<string>();
    public void Write(string line) => Lines.Add(line);
    public void Dispose() => Console.WriteLine("logger disposed after " + string.Join(", ", Lines));
}

class Sword : IWeapon { public string Name => "sword"; }
class Bow : IWeapon { public string Name { get; } public Bow(int arrows) => Name = "bow of " + arrows; }

sealed class Repository<T> : IRepository<T>
{
    readonly ILogger logger;
    public Repository(ILogger logger) => this.logger = logger;
    public string Describe()
    {
        logger.Write("asked for " + typeof(T).Name);
        return "repository of " + typeof(T).Name;
    }
}

abstract class Unit
{
    [Inject] protected readonly ILogger logger = null;
    [Inject] public IRepository<string> Names { get; private set; }
}

sealed class Hero : Unit, IDisposable
{
    static int count;
    readonly int number = ++count;
    readonly IReadOnlyList<IWeapon> weapons;
    string title;

    public Hero() => throw new InvalidOperationException("the wrong constructor");
    [Inject] public Hero(IEnumerable<IWeapon> weapons, int level)
    {
        this.weapons = weapons.ToArray();
        title = "level " + level;
    }

    [Inject] void Construct(IObjectResolver resolver, Func<int, string> naming) => title += " " + naming(weapons.Count) + (resolver != null);
    public override string ToString() => $"hero {number} {title} with {string.Join(" and ", weapons.Select(weapon => weapon.Name))}; {Names.Describe()}";
    public void Dispose() => logger.Write("hero " + number + " gone");
}

sealed class Chicken { public Chicken(Egg egg) { } }
sealed class Egg { public Egg(Chicken chicken) { } }

static class Program
{
    static void Main()
    {
        var builder = new ContainerBuilder();
        builder.Register<Logger>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
        builder.Register<IWeapon, Sword>(Lifetime.Transient);
        builder.Register<Bow>(Lifetime.Singleton).As<IWeapon>().WithParameter("arrows", 12);
        builder.Register(typeof(Repository<>), Lifetime.Singleton).As(typeof(IRepository<>));
        builder.Register<Hero>(Lifetime.Scoped).WithParameter(7);
        builder.RegisterInstance<Func<int, string>>(count => new string('*', count));
        builder.RegisterFactory<string, IWeapon>(resolver => name => name == "sword" ? new Sword() : new Bow(name.Length), Lifetime.Singleton);
        builder.RegisterBuildCallback(resolver => resolver.Resolve<ILogger>().Write("built"));

        using (IObjectResolver container = builder.Build())
        {
            Hero hero = container.Resolve<Hero>();
            Console.WriteLine(hero);
            Console.WriteLine(ReferenceEquals(hero, container.Resolve<Hero>()));
            Console.WriteLine(ReferenceEquals(container.Resolve<ILogger>(), container.Resolve<Logger>()));
            Console.WriteLine(ReferenceEquals(container.Resolve<IRepository<int>>(), container.Resolve<IRepository<int>>()));

            using (IObjectResolver scope = container.CreateScope(inner =>
            {
                inner.RegisterInstance<IWeapon>(new Bow(1));
                inner.Register(resolver => "made in " + resolver.Resolve<IRepository<Hero>>().Describe(), Lifetime.Scoped);
            }))
            {
                Hero other = scope.Resolve<Hero>();
                Console.WriteLine(other);
                Console.WriteLine($"{ReferenceEquals(hero, other)} {ReferenceEquals(other, scope.Resolve<Hero>())} {scope.Resolve<string>()}");
            }

            Console.WriteLine(container.Resolve<Func<string, IWeapon>>()("arrow").Name + " " + container.TryResolve(out Sword sword) + (sword is null));
            Console.WriteLine(Error(() => container.Resolve<Sword>()));
        }

        var circular = new ContainerBuilder();
        circular.Register<Chicken>(Lifetime.Transient);
        circular.Register<Egg>(Lifetime.Transient);
        Console.WriteLine(Error(() => circular.Build()));
    }

    static string Error(Action action)
    {
        try { action(); }
        catch (VContainerException error) { return $"{error.InvalidType.Name}: {error.Message.Split('\n')[0].Trim()}"; }
        return "no error";
    }
}
