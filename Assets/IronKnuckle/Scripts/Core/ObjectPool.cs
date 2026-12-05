#pragma warning disable CS0649
using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Reusable generic Object Pool (Assignment 4 Requirement 7 — Optimization).
    /// Eliminates Instantiate/Destroy GC spikes for frequently spawned sparks,
    /// floating damage numbers, and cash loot pickups.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly Stack<T> inactive = new Stack<T>(64);
        private readonly Func<T> factory;
        private readonly Transform poolParent;

        public int ActiveCount { get; private set; }
        public int InactiveCount => inactive.Count;

        public ObjectPool(Func<T> createFunc, Transform parent = null, int prewarmCount = 0)
        {
            factory = createFunc;
            poolParent = parent;
            for (int i = 0; i < prewarmCount; i++)
            {
                T item = factory();
                if (poolParent != null) item.transform.SetParent(poolParent, false);
                item.gameObject.SetActive(false);
                inactive.Push(item);
            }
        }

        public T Get()
        {
            T item = null;
            while (inactive.Count > 0 && item == null)
            {
                item = inactive.Pop();
            }

            if (item == null)
            {
                item = factory();
                if (poolParent != null) item.transform.SetParent(poolParent, false);
            }

            item.gameObject.SetActive(true);
            ActiveCount++;
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            if (poolParent != null) item.transform.SetParent(poolParent, false);
            inactive.Push(item);
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }

        public void Clear()
        {
            inactive.Clear();
            ActiveCount = 0;
        }
    }
}
