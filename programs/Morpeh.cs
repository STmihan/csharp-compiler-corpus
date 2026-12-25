// A small world of Morpeh: components in stashes, filters over them, and systems that change what they find.
using System;
using System.Collections.Generic;
using System.Linq;
using Scellecs.Morpeh;

struct Health : IComponent { public int value; }
struct Position : IComponent { public float x, y; }
struct Velocity : IComponent { public float x, y; }
struct Dead : IComponent { }

sealed class Spawning : IInitializer
{
    public World World { get; set; }

    public void OnAwake()
    {
        for (int i = 0; i < 5; i++)
        {
            Entity entity = World.CreateEntity();
            entity.SetComponent(new Health { value = i * 2 + 1 });
            entity.AddComponent<Position>().x = i;
            if (i % 2 == 0) entity.SetComponent(new Velocity { x = 1, y = 0.5f * i });
        }
    }

    public void Dispose() => Console.WriteLine("spawning disposed");
}

sealed class Moving : ISystem
{
    Filter filter;
    Stash<Position> positions;
    Stash<Velocity> velocities;
    public World World { get; set; }

    public void OnAwake()
    {
        filter = World.Filter.With<Position>().With<Velocity>().Without<Dead>().Build();
        positions = World.GetStash<Position>();
        velocities = World.GetStash<Velocity>();
    }

    public void OnUpdate(float deltaTime)
    {
        foreach (Entity entity in filter)
        {
            ref var position = ref positions.Get(entity);
            ref readonly var velocity = ref velocities.Get(entity);
            position.x += velocity.x * deltaTime;
            position.y += velocity.y * deltaTime;
        }
    }

    public void Dispose() { }
}

sealed class Wounding : ISystem
{
    readonly Action<int> onDeath;
    Filter living;
    public World World { get; set; }
    public Wounding(Action<int> onDeath) => this.onDeath = onDeath;
    public void OnAwake() => living = World.Filter.With<Health>().Without<Dead>().Build();

    public void OnUpdate(float deltaTime)
    {
        foreach (Entity entity in living)
        {
            ref Health health = ref entity.GetComponent<Health>();
            health.value -= 2;
            if (health.value > 0) continue;
            entity.AddComponent<Dead>();
            onDeath(health.value);
        }
    }

    public void Dispose() { }
}

sealed class Burying : ICleanupSystem
{
    Filter dead;
    public World World { get; set; }
    public void OnAwake() => dead = World.Filter.With<Dead>().Build();
    public void OnUpdate(float deltaTime) { foreach (Entity entity in dead) World.RemoveEntity(entity); }
    public void Dispose() { }
}

static class Program
{
    static string Described(World world, Filter filter)
    {
        var lines = new List<string>();
        foreach (Entity entity in filter)
        {
            Position position = entity.GetComponent<Position>(out bool isPlaced);
            entity.GetComponent<Velocity>(out bool isMoving);
            lines.Add(FormattableString.Invariant($"{entity.GetComponent<Health>().value}:{position.x},{position.y}{(isPlaced ? "" : "?")}{(isMoving ? ">" : "")}"));
        }
        return string.Join(" ", lines.OrderBy(line => line, StringComparer.Ordinal));
    }

    static void Main()
    {
        World world = World.Create();
        var deaths = new List<int>();
        SystemsGroup group = world.CreateSystemsGroup();
        var moving = new Moving();
        group.AddInitializer(new Spawning());
        group.AddSystem(moving);
        group.AddSystem(new Wounding(deaths.Add));
        group.AddSystem(new Burying());
        world.AddSystemsGroup(order: 0, group);

        Filter all = world.Filter.With<Health>().Build();
        for (int frame = 0; frame < 3; frame++)
        {
            if (frame == 2) group.DisableSystem(moving);
            world.Update(0.5f);
            world.CleanupUpdate(0.5f);
            world.Commit();
            Console.WriteLine($"{frame}: {all.GetLengthSlow()} [{Described(world, all)}] deaths {string.Join(",", deaths)}");
        }

        Entity first = all.First(), copy = world.CreateEntity();
        Stash<Health> stash = world.GetStash<Health>();
        stash.Migrate(first, copy);
        world.GetStash<Position>().Migrate(first, copy);
        world.Commit();
        Console.WriteLine($"{world.IsDisposed(first)} {first.Has<Position>()} {copy.Has<Position>()} {copy.Has<Dead>()} {copy == first} {copy.Equals(copy)}");
        ref Health added = ref stash.Get(copy, out bool exists);
        added.value = 50;
        int sum = 0;
        foreach (ref Health health in stash) sum += health.value;
        Console.WriteLine($"{exists} {stash.Length} {sum} {stash.Remove(copy)} {stash.Has(copy)}");
        world.Commit();
        Console.WriteLine($"{all.GetLengthSlow()} {all.IsEmpty()}");
        world.Dispose();
        Console.WriteLine(world.IsNullOrDisposed());
    }
}
