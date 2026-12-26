using System;
using System.Collections.Generic;
using Hamster.Rules;
using UnityEngine;

namespace Hamster.Game
{
    // 가구점에서 파는 것들. 값과 크기는 여기서 조절한다
    public sealed class FurnitureCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            // 저장 파일에 적히므로 출시 뒤에는 바꾸지 않는다
            public string Id;
            public string Name;
            public long Price;
            public bool OnWall;
            public int Width = 1;
            public int Depth = 1;
            public GameObject Prefab;
            public Sprite Icon;
        }

        [SerializeField] private Entry[] _entries;

        public IReadOnlyList<Entry> Entries => _entries;

        public FurnitureKind[] ToRules()
        {
            return Array.ConvertAll(_entries, e => new FurnitureKind(e.Id, e.Price, e.OnWall, e.Width, e.Depth));
        }

        public Entry Find(string id)
        {
            return Array.Find(_entries, e => e.Id == id);
        }
    }
}
