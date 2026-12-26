using System.Collections.Generic;
using Hamster.Rules;
using UnityEngine;

namespace Hamster.Game
{
    // 규칙의 칸을 방 안의 자리로 바꾸고, 저장된 가구를 그 자리에 세운다
    public sealed class HouseRoom : MonoBehaviour
    {
        // 칸 하나는 바닥에서 1, 벽에서는 가로 1에 세로 4/3. 걸레받이 위부터 센다
        private const float WallBottom = 0.2f;
        private const float WallTop = 4.18f;
        private const float WallRow = 4f / 3f;

        // 러그 윗면. 햄스터는 어디서나 이 높이로 걸어 러그에 발이 묻히지 않는다
        private const float WalkHeight = 0.082f;

        // 창턱 아래 칸에서는 그림이 창턱에 잘리지 않게 벽에서 더 떨어진다
        private const float BesideWindow = 0.75f;

        [SerializeField] private FurnitureCatalog _catalog;
        [SerializeField] private PixelRoomCamera _camera;
        [SerializeField] private PathWalker _hamster;

        private readonly Dictionary<OwnedFurniture, GameObject> _placed = new Dictionary<OwnedFurniture, GameObject>();
        private readonly List<(int Col, int Row)> _walk = new List<(int Col, int Row)>();
        private readonly System.Random _random = new System.Random();
        private House _house;

        public PathWalker Hamster => _hamster;

        public void Show(House house)
        {
            _house = house;
            _hamster.Route = FillRoute;
            Refresh();
            LetHamsterIn();
        }

        // 저장된 자리와 화면을 맞춘다
        public void Refresh()
        {
            for (int i = 0; i < _house.Furniture.Count; i++)
            {
                OwnedFurniture item = _house.Furniture[i];
                FurnitureKind kind = _house.KindOf(item);
                bool shown = kind != null && item.Surface != Surface.Stored;
                if (shown && !_placed.ContainsKey(item))
                {
                    _placed.Add(item, Spawn(kind));
                }
                if (_placed.TryGetValue(item, out GameObject piece))
                {
                    piece.SetActive(shown);
                    if (shown)
                    {
                        Place(piece, kind, item.Surface, item.Col, item.Row);
                    }
                }
            }
        }

        public GameObject Spawn(FurnitureKind kind)
        {
            return Instantiate(_catalog.Find(kind.Id).Prefab, transform);
        }

        // 한 번이라도 방에 놓인 가구의 모형
        public bool TryGetPiece(OwnedFurniture item, out GameObject piece)
        {
            return _placed.TryGetValue(item, out piece);
        }

        public static void Place(GameObject piece, FurnitureKind kind, Surface surface, int col, int row)
        {
            float along = -(col + kind.Width * 0.5f);
            float across = row + kind.Depth * 0.5f;
            float height = WallBottom + across * WallRow;
            Transform at = piece.transform;
            switch (surface)
            {
                case Surface.LeftWall:
                    at.SetPositionAndRotation(new Vector3(along, height, 0f), Quaternion.identity);
                    break;
                case Surface.RightWall:
                    at.SetPositionAndRotation(new Vector3(0f, height, along), Quaternion.Euler(0f, 90f, 0f));
                    break;
                default:
                    at.SetPositionAndRotation(new Vector3(along, 0f, -across), Quaternion.identity);
                    break;
            }

            // 칸보다 조금 큰 잎이나 이불이 벽에 묻히거나 방 밖으로 나가지 않게 안쪽으로 민다
            Bounds bounds = BoundsOf(piece);
            at.position -= new Vector3(Outside(bounds.min.x, bounds.max.x), Mathf.Max(0f, bounds.max.y - WallTop),
                Outside(bounds.min.z, bounds.max.z));
        }

        // 화면의 한 점에 가운데가 오도록 놓을 때의 칸. 방 밖이면 가장 가까운 칸
        public void CellAt(Vector2 screenPoint, FurnitureKind kind, out Surface surface, out int col, out int row)
        {
            Ray ray = _camera.ScreenRay(screenPoint);
            if (!kind.OnWall)
            {
                Vector3 floor = ray.GetPoint(-ray.origin.y / ray.direction.y);
                surface = Surface.Floor;
                col = Nearest(-floor.x, kind.Width, House.Cols);
                row = Nearest(-floor.z, kind.Depth, House.FloorRows);
                return;
            }

            // 카메라에서 나간 선이 먼저 닿는 벽
            float toLeft = -ray.origin.z / ray.direction.z;
            float toRight = -ray.origin.x / ray.direction.x;
            surface = toLeft < toRight ? Surface.LeftWall : Surface.RightWall;
            Vector3 wall = ray.GetPoint(Mathf.Min(toLeft, toRight));
            col = Nearest(-(toLeft < toRight ? wall.x : wall.z), kind.Width, House.Cols);
            row = Nearest((wall.y - WallBottom) / WallRow, kind.Depth, House.WallRows);
        }

        public Vector2 ScreenPointOf(GameObject piece)
        {
            return _camera.ScreenPoint(piece.transform.position);
        }

        // 화면의 한 점에 보이는 가구. 없으면 null
        public OwnedFurniture PickAt(Vector2 screenPoint)
        {
            Ray ray = _camera.ScreenRay(screenPoint);
            OwnedFurniture picked = null;
            float nearest = float.MaxValue;
            foreach (KeyValuePair<OwnedFurniture, GameObject> pair in _placed)
            {
                if (pair.Value.activeSelf && BoundsOf(pair.Value).IntersectRay(ray, out float distance) && distance < nearest)
                {
                    nearest = distance;
                    picked = pair.Key;
                }
            }
            return picked;
        }

        // 놓을 칸을 보여 주는 판의 자리
        public static void PlaceMark(Transform mark, Surface surface, int col, int row)
        {
            float along = -(col + 0.5f);
            float height = WallBottom + (row + 0.5f) * WallRow;
            switch (surface)
            {
                case Surface.LeftWall:
                    mark.SetPositionAndRotation(new Vector3(along, height, -0.08f), Quaternion.identity);
                    break;
                case Surface.RightWall:
                    mark.SetPositionAndRotation(new Vector3(-0.08f, height, along), Quaternion.Euler(0f, 90f, 0f));
                    break;
                default:
                    mark.SetPositionAndRotation(new Vector3(along, 0.1f, -(row + 0.5f)), Quaternion.Euler(90f, 0f, 0f));
                    break;
            }
            // 칸 그림은 30도트, 곧 0.5칸이다
            mark.localScale = new Vector3(1.84f, surface == Surface.Floor ? 1.84f : 1.84f * WallRow, 1f);
        }

        // 가구를 옮기는 동안에는 자리를 비켜 준다
        public void SendHamsterOut()
        {
            _hamster.gameObject.SetActive(false);
        }

        // 서 있던 칸에 가구가 놓였으면 가장 가까운 빈칸에서 나온다
        public void LetHamsterIn()
        {
            (int col, int row) = CellOf(_hamster.transform.position);
            (int Col, int Row) free = _house.FindStand(col, row);
            _hamster.StandAt(free == (col, row) ? _hamster.transform.position : Standing(free.Col, free.Row));
            _hamster.gameObject.SetActive(true);
        }

        private void FillRoute(List<Vector3> path)
        {
            (int col, int row) = CellOf(_hamster.transform.position);
            _house.FindWalk(col, row, _random, _walk);
            foreach ((int c, int r) in _walk)
            {
                path.Add(Standing(c, r));
            }
        }

        public static (int Col, int Row) CellOf(Vector3 position)
        {
            return (Mathf.Clamp(Mathf.FloorToInt(-position.x), 0, House.Cols - 1),
                Mathf.Clamp(Mathf.FloorToInt(-position.z), 0, House.FloorRows - 1));
        }

        private static Vector3 Standing(int col, int row)
        {
            float fromWall = col == 0 && row >= 1 && row <= 4 ? BesideWindow : col + 0.5f;
            return new Vector3(-fromWall, WalkHeight, -(row + 0.5f));
        }

        private static float Outside(float min, float max)
        {
            return max > 0f ? max : Mathf.Min(0f, min + House.Cols);
        }

        private static int Nearest(float at, int size, int count)
        {
            return Mathf.Clamp(Mathf.RoundToInt(at - size * 0.5f), 0, count - size);
        }

        private static Bounds BoundsOf(GameObject piece)
        {
            return piece.GetComponentInChildren<MeshRenderer>().bounds;
        }
    }
}
