using System;
using System.Collections.Generic;

namespace UF.Core
{
    /// <summary>
    /// Allocation-free pool for reference types that are created frequently (audio voices,
    /// replay frames, UI rows). Objects are reused instead of being re-allocated every frame.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Func<T> factory;
        private readonly Action<T> onGet;
        private readonly Action<T> onReturn;
        private readonly Stack<T> items;

        public ObjectPool(Func<T> factory, Action<T> onGet = null, Action<T> onReturn = null, int prewarm = 0)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
            this.onGet = onGet;
            this.onReturn = onReturn;
            this.items = new Stack<T>(prewarm > 0 ? prewarm : 8);

            for (int i = 0; i < prewarm; i++)
            {
                items.Push(this.factory());
            }
        }

        public int InactiveCount => items.Count;

        public T Get()
        {
            T item = items.Count > 0 ? items.Pop() : factory();
            onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                return;
            }

            onReturn?.Invoke(item);
            items.Push(item);
        }

        public void Clear()
        {
            items.Clear();
        }
    }
}
