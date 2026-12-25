using System;
using System.Collections.Generic;

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 arg0);
    public delegate void UnityAction<T0, T1>(T0 arg0, T1 arg1);

    public class UnityEvent
    {
        readonly List<UnityAction> calls = new List<UnityAction>();
        public int Count => calls.Count;
        public void AddListener(UnityAction call) => calls.Add(call);
        /// <summary>It finds the listener by the equality of delegates: one target and one method.</summary>
        public void RemoveListener(UnityAction call) => calls.RemoveAll(call.Equals);
        public void Invoke() { foreach (UnityAction call in calls.ToArray()) call(); }
    }

    public class UnityEvent<T0>
    {
        readonly List<UnityAction<T0>> calls = new List<UnityAction<T0>>();
        public int Count => calls.Count;
        public void AddListener(UnityAction<T0> call) => calls.Add(call);
        public void RemoveListener(UnityAction<T0> call) => calls.RemoveAll(call.Equals);
        public void Invoke(T0 arg0) { foreach (UnityAction<T0> call in calls.ToArray()) call(arg0); }
    }

    public class UnityEvent<T0, T1>
    {
        readonly List<UnityAction<T0, T1>> calls = new List<UnityAction<T0, T1>>();
        public int Count => calls.Count;
        public void AddListener(UnityAction<T0, T1> call) => calls.Add(call);
        public void Invoke(T0 arg0, T1 arg1) { foreach (UnityAction<T0, T1> call in calls.ToArray()) call(arg0, arg1); }
    }
}
