using System;
using System.Collections.Generic;

namespace Hamster.Rules
{
    // 방 하나에 가구를 사고 놓는 규칙. 칸은 두 벽이 만나는 구석이 (0, 0)이다
    public sealed class House
    {
        public const int Cols = 6;
        public const int FloorRows = 6;
        public const int WallRows = 3;

        private readonly GameSave _save;

        // 길을 찾을 때 쓰는 칸 번호(row * Cols + col)
        private readonly int[] _reached = new int[Cols * FloorRows];
        private readonly int[] _cameFrom = new int[Cols * FloorRows];
        private readonly Dictionary<string, FurnitureKind> _kinds = new Dictionary<string, FurnitureKind>();

        public House(GameSave save, IEnumerable<FurnitureKind> kinds)
        {
            _save = save;
            foreach (FurnitureKind kind in kinds)
            {
                _kinds.Add(kind.Id, kind);
            }

            // 규칙이 바뀌어 놓을 수 없게 된 가구는 잃지 않고 보관함으로 옮긴다
            var placed = new List<OwnedFurniture>(_save.Furniture);
            var spots = new List<(Surface Surface, int Col, int Row)>();
            foreach (OwnedFurniture item in placed)
            {
                spots.Add((item.Surface, item.Col, item.Row));
                // 이 버전이 모르는 가구는 다음 버전이 되살릴 수 있게 그대로 둔다
                if (KindOf(item) != null)
                {
                    item.Surface = Surface.Stored;
                }
            }
            for (int i = 0; i < placed.Count; i++)
            {
                FurnitureKind kind = KindOf(placed[i]);
                if (kind != null && CanPlace(kind, placed[i], spots[i].Surface, spots[i].Col, spots[i].Row))
                {
                    Put(placed[i], spots[i].Surface, spots[i].Col, spots[i].Row);
                }
            }
        }

        // 돈이나 가구가 바뀐 뒤 부른다
        public event Action Changed;

        public long Money => _save.Money;
        public IReadOnlyList<OwnedFurniture> Furniture => _save.Furniture;

        // 이 버전이 모르는 가구면 null
        public FurnitureKind KindOf(OwnedFurniture item)
        {
            return item.Kind != null && _kinds.TryGetValue(item.Kind, out FurnitureKind kind) ? kind : null;
        }

        public OwnedFurniture FindStored(FurnitureKind kind)
        {
            foreach (OwnedFurniture item in _save.Furniture)
            {
                if (item.Surface == Surface.Stored && item.Kind == kind.Id)
                {
                    return item;
                }
            }
            return null;
        }

        public int CountStored(FurnitureKind kind)
        {
            int count = 0;
            foreach (OwnedFurniture item in _save.Furniture)
            {
                count += item.Surface == Surface.Stored && item.Kind == kind.Id ? 1 : 0;
            }
            return count;
        }

        public static int RowsOf(Surface surface)
        {
            return surface == Surface.Floor ? FloorRows : WallRows;
        }

        // moving은 옮기는 중인 가구라 자기 자리를 비운 것으로 친다. 새로 사는 것이면 null
        public bool CanPlace(FurnitureKind kind, OwnedFurniture moving, Surface surface, int col, int row)
        {
            bool fits = kind.OnWall ? surface == Surface.LeftWall || surface == Surface.RightWall : surface == Surface.Floor;
            if (!fits || col < 0 || row < 0 || col + kind.Width > Cols || row + kind.Depth > RowsOf(surface))
            {
                return false;
            }

            for (int c = col; c < col + kind.Width; c++)
            {
                for (int r = row; r < row + kind.Depth; r++)
                {
                    if (!IsFree(surface, c, r, moving))
                    {
                        return false;
                    }
                }
            }

            // 햄스터가 설 칸은 하나라도 남긴다
            return surface != Surface.Floor || CountFreeFloor(moving) > kind.Width * kind.Depth;
        }

        public bool IsFree(Surface surface, int col, int row, OwnedFurniture ignored = null)
        {
            if (IsBuiltIn(surface, col, row))
            {
                return false;
            }

            foreach (OwnedFurniture item in _save.Furniture)
            {
                FurnitureKind kind = KindOf(item);
                if (item != ignored && kind != null && item.Surface == surface
                    && col >= item.Col && col < item.Col + kind.Width && row >= item.Row && row < item.Row + kind.Depth)
                {
                    return false;
                }
            }
            return true;
        }

        // 가운데에서 가장 가까운 놓을 수 있는 자리. 없으면 false이고 가운데를 준다
        public bool FindSpot(FurnitureKind kind, OwnedFurniture moving, out Surface surface, out int col, out int row)
        {
            surface = kind.OnWall ? Surface.LeftWall : Surface.Floor;
            col = (Cols - kind.Width) / 2;
            row = (RowsOf(surface) - kind.Depth + 1) / 2;
            int middleCol = col;
            int middleRow = row;
            int nearest = int.MaxValue;
            for (Surface s = surface; s <= (kind.OnWall ? Surface.RightWall : Surface.Floor); s++)
            {
                for (int c = 0; c <= Cols - kind.Width; c++)
                {
                    for (int r = 0; r <= RowsOf(s) - kind.Depth; r++)
                    {
                        int distance = Math.Abs(c - middleCol) + Math.Abs(r - middleRow);
                        if (distance < nearest && CanPlace(kind, moving, s, c, r))
                        {
                            nearest = distance;
                            surface = s;
                            col = c;
                            row = r;
                        }
                    }
                }
            }
            return nearest != int.MaxValue;
        }

        // 사서 바로 놓는다. 돈이 모자라거나 놓을 수 없는 자리면 아무것도 바뀌지 않는다
        public bool TryBuy(FurnitureKind kind, Surface surface, int col, int row)
        {
            if (_save.Money < kind.Price || !CanPlace(kind, null, surface, col, row))
            {
                return false;
            }

            _save.Money -= kind.Price;
            var item = new OwnedFurniture { Kind = kind.Id };
            _save.Furniture.Add(item);
            Put(item, surface, col, row);
            Changed?.Invoke();
            return true;
        }

        public bool TryPlace(OwnedFurniture item, Surface surface, int col, int row)
        {
            FurnitureKind kind = KindOf(item);
            if (kind == null || !CanPlace(kind, item, surface, col, row))
            {
                return false;
            }

            Put(item, surface, col, row);
            Changed?.Invoke();
            return true;
        }

        public void Store(OwnedFurniture item)
        {
            Put(item, Surface.Stored, 0, 0);
            Changed?.Invoke();
        }

        // 햄스터가 지금 칸에서 걸어갈 수 있는 빈칸 하나를 골라, 지나갈 칸을 차례로 담는다. 갈 곳이 없으면 비어 있다
        // 놀이 중에 되풀이해 부르므로 메모리를 새로 잡지 않는다
        public void FindWalk(int col, int row, Random random, List<(int Col, int Row)> path)
        {
            path.Clear();
            int start = row * Cols + col;
            Array.Fill(_cameFrom, -1);
            int count = Spread(start);
            if (count < 2)
            {
                return;
            }

            for (int cell = _reached[random.Next(1, count)]; cell != start; cell = _cameFrom[cell])
            {
                path.Add((cell % Cols, cell / Cols));
            }
            path.Reverse();
        }

        // start에서 걸어갈 수 있는 칸을 _reached에 담고 그 수를 준다
        private int Spread(int start)
        {
            _cameFrom[start] = start;
            _reached[0] = start;
            int count = 1;
            for (int i = 0; i < count; i++)
            {
                int cell = _reached[i];
                int c = cell % Cols;
                int r = cell / Cols;
                Reach(cell, c + 1, r, ref count);
                Reach(cell, c - 1, r, ref count);
                Reach(cell, c, r + 1, ref count);
                Reach(cell, c, r - 1, ref count);
            }

            return count;
        }

        private void Reach(int from, int col, int row, ref int count)
        {
            if (col < 0 || col >= Cols || row < 0 || row >= FloorRows)
            {
                return;
            }

            int cell = row * Cols + col;
            if (_cameFrom[cell] < 0 && IsFree(Surface.Floor, col, row))
            {
                _cameFrom[cell] = from;
                _reached[count++] = cell;
            }
        }

        // 햄스터가 가구 사이에 갇히지 않게, 이어진 빈칸이 가장 많은 곳에서 가장 가까운 칸을 준다
        // 지금 칸이 그 안에 있으면 그대로다
        public (int Col, int Row) FindStand(int col, int row)
        {
            int best = row * Cols + col;
            int widest = 0;
            int nearest = int.MaxValue;
            Array.Fill(_cameFrom, -1);
            for (int start = 0; start < _cameFrom.Length; start++)
            {
                if (_cameFrom[start] >= 0 || !IsFree(Surface.Floor, start % Cols, start / Cols))
                {
                    continue;
                }

                int count = Spread(start);
                for (int i = 0; i < count; i++)
                {
                    int cell = _reached[i];
                    int distance = Math.Abs(cell % Cols - col) + Math.Abs(cell / Cols - row);
                    if (count > widest || (count == widest && distance < nearest))
                    {
                        widest = count;
                        nearest = distance;
                        best = cell;
                    }
                }
            }
            return (best % Cols, best / Cols);
        }

        private int CountFreeFloor(OwnedFurniture ignored)
        {
            int count = 0;
            for (int c = 0; c < Cols; c++)
            {
                for (int r = 0; r < FloorRows; r++)
                {
                    count += IsFree(Surface.Floor, c, r, ignored) ? 1 : 0;
                }
            }
            return count;
        }

        // 처음부터 방에 있는 것: 동전 더미, 씨앗 그릇, 우편함, 창문
        private static bool IsBuiltIn(Surface surface, int col, int row)
        {
            switch (surface)
            {
                case Surface.Floor:
                    return (col == 1 && row == 4) || (col == 2 && row == 5) || (col == 5 && row == 2);
                case Surface.RightWall:
                    return col >= 1 && col <= 4 && row >= 1;
                default:
                    return false;
            }
        }

        private static void Put(OwnedFurniture item, Surface surface, int col, int row)
        {
            item.Surface = surface;
            item.Col = col;
            item.Row = row;
        }
    }
}
