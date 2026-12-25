// What C# looks like in a Unity project, against a stub of UnityEngine: operators on objects that were
// destroyed, coroutines, fields as Unity saves them, structs behind references, and unmanaged memory.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityConstructions;
using UnityEngine;
using Object = UnityEngine.Object;

class Boss : Enemy { public int phase = 2; }

static class Program
{
    static Enemy Create(string name) => new GameObject(name).AddComponent<Enemy>();

    static void Print(string title, params string[] lines)
    {
        Console.WriteLine(title);
        foreach (string line in lines) Console.WriteLine("  " + line);
    }

    static string Outside<T>(T target) where T : Component =>
        $"{target == null} {target != null} {(bool)target} {target?.gameObject.name} {(target ? target.transform.position : -Vector3.one)}";

    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        RunObjects();
        RunCoroutines();

        var player = new GameObject("player").AddComponent<Player>();
        player.Died += () => Console.WriteLine("died");
        player.Kill();
        Print("fields", player.Values(), Player.FieldsOf(typeof(Player)), Player.FieldsOf(typeof(Slot)), Player.FieldsOf(typeof(Body)));

        var pool = new Pool<Body>();
        pool.Add(new Body { position = Vector3.up });
        ref var body = ref pool[0];
        body.position.y += 0.5f;
        Print("references", References.Moved(), References.Copied(pool), References.Assigned(player.transform), $"{body.Height} {body.hits}");

        player.gameObject.layer = 8;
        LayerMask mask = ~LayerMask.GetMask("UI");
        mask |= player.ground;
        Print("values", Values.Layers(player.gameObject), Values.Vectors(true), Values.Vectors(false), Values.Colors(), Values.Contextual(), $"{mask.value} {mask == ~0}");

        Print("memory", Memory.Sizes(), Memory.Overlaid(), Memory.FixedBuffers(), Memory.Pointers(), Memory.FunctionPointers(), Memory.Hidden(), Memory.Reinterpreted());
        Print("generics", Generics.Virtual(new Quoting(), new Listing<Player>()), Generics.Virtual(new Listing<int>(), new Quoting()),
            Generics.VirtualOn(new Quoting()), Generics.Statics(), Generics.Singletons(), Generics.Published());
        RunDelegates();
    }

    static void RunObjects()
    {
        Enemy alive = Create("alive"), dead = Create("dead"), none = null;
        Enemy boss = new GameObject("boss").AddComponent<Boss>();
        alive.target = boss;
        dead.target = boss;
        boss.target = alive.target.target;
        Object.DestroyImmediate(dead.gameObject);
        foreach (Enemy enemy in new[] { alive, dead, none })
        {
            Print(enemy is null ? "null" : enemy.name, Objects.Compared(enemy), Objects.Conditions(enemy, boss), Objects.Conditions(boss, enemy),
                Objects.Coalesced(enemy, boss), Objects.Matched(enemy), Objects.ComparedAs(enemy, boss), Objects.ComparedAs<Object>(enemy, null),
                Objects.ComparedAsClass(enemy), Objects.ComparedAsBoth(enemy), Outside(enemy));
        }
        boss.GetComponent<Enemy>().Health = 1;
        Transform root = alive.transform;
        boss.transform.parent = root;
        new GameObject("child").transform.parent = root;
        Transform cache = null;
        Print("others", Objects.Matched(boss), Objects.Matched(root), Objects.Matched(dead.transform), Objects.Matched(boss.gameObject),
            Objects.Names(root), Objects.Find(boss.gameObject, ref cache).name, Objects.Find(alive.gameObject, ref cache).name,
            (alive.GetComponent<IDamageable>() as Object ? "damageable" : "-") + dead.TryGetComponent(out Enemy found) + (found == null));
    }

    static void RunCoroutines()
    {
        var spawner = new GameObject("spawner").AddComponent<Spawner>();

        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Time.time += Time.deltaTime;
                spawner.RunFrame();
            }
        }

        string Logged()
        {
            string text = string.Join(", ", spawner.Log);
            spawner.Log.Clear();
            return text;
        }

        spawner.StartCoroutine(spawner.Guarded(2, 5));
        Frames(3);
        string finished = Logged();
        spawner.StartCoroutine(spawner.Guarded(3, 1));
        Frames(3);
        string returned = Logged();
        Coroutine stopped = spawner.StartCoroutine(spawner.Guarded(3, 5));
        Frames(1);
        spawner.StopCoroutine(stopped);
        Print("coroutines", finished, returned, Logged());

        var later = new List<Func<string>>();
        spawner.StartCoroutine(spawner.Captured("p", later));
        string during = later[0]();
        Frames(5);
        string waiting = later[2]() + Logged();
        spawner.IsReady = true;
        Frames(1);
        Print("captures", during, waiting, Logged(), string.Join(" ", later.ConvertAll(read => read())));

        spawner.StartCoroutine(spawner.Nested());
        Frames(8);
        string nested = Logged();
        spawner.StartCoroutine(spawner.Failing(i => i == 1 ? throw new InvalidOperationException("one") : i));
        Frames(4);
        string failing = Logged();
        spawner.transform.position = Vector3.one;
        foreach (string name in new[] { "a", "b" }) new GameObject(name).transform.parent = spawner.transform;
        spawner.StartCoroutine(spawner.Children(spawner.transform));
        Frames(3);
        string children = Logged();
        spawner.StartCoroutine(spawner.Guarded(9, 9));
        Object.DestroyImmediate(spawner.gameObject);
        Print("more", nested, failing, children, Logged(), string.Join(" ", Spawner.Every(new List<int> { 1, 2, 3, 4, 5 }, 2)));
        IEnumerator untouched = spawner.Guarded(1, 1);
        (untouched as IDisposable).Dispose();
        // Not what `MoveNext` says now: `csc` lets a disposed iterator go on before the .NET 9 SDK, and stops it since.
        Console.WriteLine($"  {spawner.Log.Count} {spawner == null}");
    }

    static void RunDelegates()
    {
        var button = new GameObject("button").AddComponent<Button>();
        Menu menu = new GameObject("menu").AddComponent<PauseMenu>();
        menu.Bind(button);
        button.onClick.Invoke();
        button.onSelect.Invoke(2);
        button.onDrag.Invoke(Vector2.up, "drag");
        Print("delegates", string.Join(", ", menu.Log), menu.Unbind(button), Menu.Identity(), menu.Captured(), menu.Converted(true), menu.Converted(false), menu.Pressed(button));
    }
}
