using System.Collections.Generic;
using UnityEngine;

namespace Optimization.PR5
{
    // One consumer rents and returns a fixed wave of identical markers.
    internal sealed class MarkerPool
    {
        private readonly Stack<GameObject> available;
        private readonly GameObject template;
        private readonly int retainedCapacity;
        public int AvailableCount => available.Count;

        public MarkerPool(GameObject template, int capacity)
        {
            this.template = template;
            retainedCapacity = capacity;
            available = new Stack<GameObject>(capacity);
            for (int i = 0; i < capacity; i++)
                available.Push(Object.Instantiate(template));
        }

        public GameObject Rent(Vector3 position)
        {
            var marker = available.Count > 0 ? available.Pop() : Object.Instantiate(template);
            marker.transform.position = position;
            marker.SetActive(true);
            return marker;
        }

        public void Return(GameObject marker)
        {
            marker.SetActive(false);
            if (available.Count < retainedCapacity)
                available.Push(marker);
            else
                Object.Destroy(marker);
        }

        public void Dispose()
        {
            while (available.Count > 0)
                Object.Destroy(available.Pop());
        }
    }
}
