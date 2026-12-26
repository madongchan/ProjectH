using System;
using Hamster.Rules;
using UnityEngine;

namespace Hamster.Game
{
    // 가구 하나를 손가락으로 끌어 자리를 고른다. 놓을 수 있는 칸은 초록, 없는 칸은 빨강
    public sealed class HousePlacer : MonoBehaviour
    {
        private static readonly Color Free = new Color(0.36f, 0.75f, 0.42f, 0.32f);
        private static readonly Color Taken = new Color(0.9f, 0.33f, 0.28f, 0.32f);
        private static readonly Color Under = new Color(0f, 0f, 0f, 0.4f);

        [SerializeField] private HouseRoom _room;
        [SerializeField] private SpriteRenderer _markPrefab;
        [SerializeField] private Material _normal;
        [SerializeField] private Material _good;
        [SerializeField] private Material _bad;

        private SpriteRenderer[] _marks;
        private House _house;
        private GameObject _piece;
        private MeshRenderer _renderer;
        private bool _isRoomPiece;
        private Vector2 _point;
        private Surface _surface;
        private int _col;
        private int _row;

        // 놓을 수 있는지가 바뀔 수 있을 때마다 부른다
        public event Action<bool> Moved;

        public bool IsActive => _piece != null;
        public FurnitureKind Kind { get; private set; }

        // 이미 방에 있거나 보관함에 있던 가구. 새로 사는 것이면 null
        public OwnedFurniture Item { get; private set; }

        public void Begin(House house, FurnitureKind kind, OwnedFurniture item)
        {
            _house = house;
            Kind = kind;
            Item = item;
            _isRoomPiece = item != null && item.Surface != Surface.Stored && _room.TryGetPiece(item, out _piece);
            if (_isRoomPiece)
            {
                (_surface, _col, _row) = (item.Surface, item.Col, item.Row);
            }
            else
            {
                _piece = _room.Spawn(kind);
                house.FindSpot(kind, item, out _surface, out _col, out _row);
            }

            _renderer = _piece.GetComponentInChildren<MeshRenderer>();
            _room.SendHamsterOut();
            HouseRoom.Place(_piece, kind, _surface, _col, _row);
            _point = _room.ScreenPointOf(_piece);
            Show();
        }

        // 손가락이 움직인 만큼(픽셀) 가구도 움직인다. 어디를 잡고 끌어도 된다
        public void Drag(Vector2 delta)
        {
            _point += delta;
            _room.CellAt(_point, Kind, out Surface surface, out int col, out int row);
            if ((surface, col, row) != (_surface, _col, _row))
            {
                (_surface, _col, _row) = (surface, col, row);
                HouseRoom.Place(_piece, Kind, surface, col, row);
                Show();
            }
        }

        // 지금 자리에 놓는다. 새 가구면 이때 값을 낸다
        public bool TryPut()
        {
            bool done = Item == null
                ? _house.TryBuy(Kind, _surface, _col, _row)
                : _house.TryPlace(Item, _surface, _col, _row);
            if (done)
            {
                End();
            }
            return done;
        }

        // 옮기던 가구를 보관함에 넣는다
        public void PutAway()
        {
            _house.Store(Item);
            End();
        }

        // 아무것도 바꾸지 않고 그만둔다
        public void End()
        {
            if (_isRoomPiece)
            {
                _renderer.sharedMaterial = _normal;
            }
            else
            {
                // 저장된 자리에는 HouseRoom이 새로 세운다
                Destroy(_piece);
            }

            _piece = null;
            Kind = null;
            Item = null;
            foreach (SpriteRenderer mark in _marks)
            {
                mark.enabled = false;
            }
            _room.Refresh();
            _room.LetHamsterIn();
        }

        private void Show()
        {
            bool can = _house.CanPlace(Kind, Item, _surface, _col, _row);
            _renderer.sharedMaterial = can ? _good : _bad;
            ShowMarks(can);
            Moved?.Invoke(can);
        }

        private void ShowMarks(bool can)
        {
            if (_marks == null)
            {
                _marks = new SpriteRenderer[House.Cols * Mathf.Max(House.FloorRows, House.WallRows * 2)];
                for (int i = 0; i < _marks.Length; i++)
                {
                    _marks[i] = Instantiate(_markPrefab, transform);
                }
            }

            for (int i = 0; i < _marks.Length; i++)
            {
                int col = i % House.Cols;
                int row = i / House.Cols;
                Surface surface = Surface.Floor;
                if (Kind.OnWall)
                {
                    surface = row < House.WallRows ? Surface.LeftWall : Surface.RightWall;
                    row %= House.WallRows;
                }

                bool under = surface == _surface && col >= _col && col < _col + Kind.Width
                    && row >= _row && row < _row + Kind.Depth;
                Color color = (under ? can : _house.IsFree(surface, col, row, Item)) ? Free : Taken;
                HouseRoom.PlaceMark(_marks[i].transform, surface, col, row);
                _marks[i].color = under ? color + Under : color;
                _marks[i].enabled = true;
            }
        }
    }
}
