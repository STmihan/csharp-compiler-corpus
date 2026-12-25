using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UnityConstructions
{
    public class Button : MonoBehaviour
    {
        public readonly UnityEvent onClick = new UnityEvent();
        public readonly UnityEvent<int> onSelect = new UnityEvent<int>();
        public readonly UnityEvent<Vector3, string> onDrag = new UnityEvent<Vector3, string>();
        public event UnityAction Pressed;
        public UnityAction<int> Selected { get; set; }
        public void Press() { Pressed?.Invoke(); onClick.Invoke(); }
        public bool HasListeners => Pressed != null;
    }

    public class Menu : MonoBehaviour
    {
        public readonly List<string> Log = new List<string>();
        static int statics;
        int clicks;

        void OnClick() => Log.Add("click " + ++clicks);
        void OnSelect(int index) => Log.Add("select " + index);
        void OnSelect(string name) => Log.Add("never " + name);
        void OnSelect() => Log.Add("nothing");
        static void OnStatic() => statics++;
        void Show<T>(T value) => Log.Add(typeof(T).Name + " " + value);
        protected virtual void OnVirtual() => Log.Add("menu");
        void OnDrag(Vector3 to, object what) => Log.Add($"{to} {what}");

        public void Bind(Button button)
        {
            button.onClick.AddListener(OnClick);
            button.onClick.AddListener(OnSelect);
            button.onClick.AddListener(OnStatic);
            button.onClick.AddListener(OnVirtual);
            button.onClick.AddListener(() => Log.Add("lambda"));
            button.onClick.AddListener(delegate { clicks += 10; });
            button.onClick.AddListener(static () => statics += 10);
            button.onSelect.AddListener(OnSelect);
            button.onSelect.AddListener(Show);
            button.onSelect.AddListener(_ => OnClick());
            button.onSelect.AddListener(delegate { Log.Add("any"); });
            button.onDrag.AddListener(OnDrag);
            button.onDrag.AddListener((_, _) => Log.Add("dragged"));
            button.onDrag.AddListener((to, what) => { to.x++; Log.Add(to + what); });
        }

        /// <summary>A method group is a new delegate that equals the last one, a lambda is not.</summary>
        public string Unbind(Button button)
        {
            int before = button.onClick.Count;
            button.onClick.RemoveListener(OnClick);
            button.onClick.RemoveListener(new UnityAction(OnStatic));
            button.onClick.RemoveListener(() => Log.Add("lambda"));
            return $"{before} {button.onClick.Count} {statics}";
        }

        /// <summary>A static method group is made into a delegate each time before C# 11, and kept since.</summary>
        static UnityAction Static() => OnStatic;
        static UnityAction Kept() => () => OnStatic();
        public static string Identity() => $"{ReferenceEquals(Static(), Static())} {Static() == Static()} {ReferenceEquals(Kept(), Kept())}";

        public string Captured()
        {
            var actions = new List<UnityAction>();
            string text = "";
            for (int i = 0; i < 3; i++) actions.Add(() => text += i);
            foreach (string name in new[] { "x", "y" }) actions.Add(() => text += name);
            for (int i = 0; i < 2; i++) { int index = i; actions.Add(() => { text += index; index += 5; }); }
            foreach (UnityAction action in actions) action();
            actions[5]();
            return text;
        }

        public string Converted(bool flag)
        {
            Log.Clear();
            Action plain = OnClick;
            UnityAction wrapped = new UnityAction(plain), invoked = plain.Invoke;
            UnityAction chosen = flag ? OnVirtual : OnStatic;
            UnityAction all = wrapped + invoked + chosen;
            all += OnSelect;
            all -= invoked;
            all();
            Vector2 offset = Vector2.right;
            Func<string> onCopy = offset.ToString;
            offset.x = 9;
            UnityAction<int> select = flag ? (UnityAction<int>)OnSelect : null;
            select?.Invoke(4);
            void Local(int value) => Log.Add("local " + value + offset);
            select = Local;
            select += Show;
            select(6);
            return string.Join(", ", Log) + $" | {all.GetInvocationList().Length} {onCopy()}";
        }

        public string Pressed(Button button)
        {
            Log.Clear();
            button.Pressed += OnClick;
            button.Pressed += Once;
            button.Selected += OnSelect;
            button.Selected(1);
            button.Press();
            button.Press();
            button.Pressed -= OnClick;
            return string.Join(", ", Log) + " " + button.HasListeners;

            void Once()
            {
                Log.Add("once");
                button.Pressed -= Once;
            }
        }
    }

    public class PauseMenu : Menu
    {
        protected override void OnVirtual()
        {
            UnityAction above = base.OnVirtual;
            above();
            Log.Add("pause");
        }
    }
}
