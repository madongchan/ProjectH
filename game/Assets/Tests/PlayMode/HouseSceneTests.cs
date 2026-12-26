using System.Collections;
using System.IO;
using System.Linq;
using Hamster.Game;
using Hamster.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Hamster.PlayTests
{
    public sealed class HouseSceneTests
    {
        private HouseSceneBoot _boot;
        private HouseHud _hud;
        private HousePlacer _placer;
        private HouseRoom _room;

        private IEnumerator Open()
        {
            // 앱을 새로 켠 것처럼 파일에서 읽는다
            GameSaves.Close();
            yield return SceneManager.LoadSceneAsync("House");
            // 방 화면의 크기는 첫 LateUpdate에서 정해진다
            yield return null;
            yield return null;
            Find();
        }

        private void Find()
        {
            _boot = Object.FindAnyObjectByType<HouseSceneBoot>();
            _hud = Object.FindAnyObjectByType<HouseHud>();
            _placer = Object.FindAnyObjectByType<HousePlacer>();
            _room = Object.FindAnyObjectByType<HouseRoom>();
        }

        // 앞 시험의 합치기 장면이 닫히며 남은 돈을 쓰면 이 시험의 저장을 덮는다
        [UnitySetUp]
        public IEnumerator CloseLastScene()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
        }

        // 화면에서 그 칸의 가운데로 끌고 간다
        private void DragTo(Surface surface, int col, int row)
        {
            var target = new GameObject("Target");
            HouseRoom.PlaceMark(target.transform, surface, col, row);
            GameObject piece = GameObject.Find("Room").transform.GetChild(GameObject.Find("Room").transform.childCount - 1).gameObject;
            // 두 칸짜리는 가운데가 칸 경계이므로 양 끝 칸의 가운데를 겨눈다
            Vector2 first = _room.ScreenPointOf(target);
            HouseRoom.PlaceMark(target.transform, surface, col + _placer.Kind.Width - 1, row + _placer.Kind.Depth - 1);
            Vector2 way = (first + _room.ScreenPointOf(target)) * 0.5f - _room.ScreenPointOf(piece);
            for (int i = 0; i < 20; i++)
            {
                _placer.Drag(way / 20f);
            }
            Object.DestroyImmediate(target);
        }

        [UnityTest]
        public IEnumerator Bought_furniture_and_money_are_there_after_reopening()
        {
            SaveFolder.Start(1000);
            yield return Open();
            StringAssert.StartsWith("1,000", _hud.Money.text);
            Assert.IsTrue(_hud.Cards[0].Button.interactable);
            Assert.IsFalse(_hud.Cards[5].Button.interactable, "침대는 살 돈이 없다");

            _hud.OpenShopButton.onClick.Invoke();
            Assert.IsTrue(_hud.IsShopShown);
            _hud.Cards[0].Button.onClick.Invoke();
            Assert.IsTrue(_hud.IsPlacingShown);
            Assert.IsFalse(_hud.IsShopShown);
            Assert.AreEqual(1000, _boot.House.Money, "놓기 전에는 돈을 내지 않는다");
            _hud.PutButton.onClick.Invoke();
            Assert.IsFalse(_placer.IsActive);
            Assert.AreEqual("200", _hud.Money.text);

            yield return Open();
            Assert.AreEqual(200, _boot.House.Money);
            Assert.AreEqual(Surface.Floor, _boot.House.Furniture.Single().Surface);
        }

        [UnityTest]
        public IEnumerator Cancelled_purchase_changes_nothing()
        {
            SaveFolder.Start(1000);
            yield return Open();
            int pieces = _room.transform.childCount;
            _hud.Cards[0].Button.onClick.Invoke();
            _hud.CancelButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(pieces, _room.transform.childCount);
            Assert.AreEqual(1000, _boot.House.Money);
            Assert.IsEmpty(_boot.House.Furniture);
            Assert.IsTrue(_room.Hamster.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Tapped_furniture_moves_and_goes_to_storage_and_back()
        {
            SaveFolder.Start(1000);
            yield return Open();
            _hud.Cards[0].Button.onClick.Invoke();
            DragTo(Surface.Floor, 4, 4);
            _hud.PutButton.onClick.Invoke();
            OwnedFurniture chair = _boot.House.Furniture.Single();
            Assert.AreEqual((4, 4), (chair.Col, chair.Row));
            Assert.IsTrue(_room.TryGetPiece(chair, out GameObject piece));
            Vector2 at = _room.ScreenPointOf(piece) + new Vector2(0f, 10f);
            Assert.AreSame(chair, _room.PickAt(at));

            var touch = Object.FindAnyObjectByType<RoomTouch>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = at };
            touch.OnPointerClick(pointer);
            Assert.IsTrue(_placer.IsActive);
            Assert.IsTrue(_hud.PutAwayButton.gameObject.activeSelf);
            _hud.PutAwayButton.onClick.Invoke();
            Assert.AreEqual(Surface.Stored, chair.Surface);
            Assert.IsFalse(piece.activeSelf);
            StringAssert.Contains("보관함", _hud.Cards[0].Price.text);

            _hud.Cards[0].Button.onClick.Invoke();
            _hud.PutButton.onClick.Invoke();
            Assert.AreEqual(Surface.Floor, chair.Surface);
            Assert.AreEqual(200, _boot.House.Money);
            Assert.IsTrue(piece.activeSelf);
        }

        [UnityTest]
        public IEnumerator Furniture_cannot_be_put_on_a_taken_cell()
        {
            SaveFolder.Start(5000);
            yield return Open();
            _hud.Cards[0].Button.onClick.Invoke();
            DragTo(Surface.Floor, 1, 4);
            Assert.IsFalse(_hud.PutButton.interactable, "동전 더미 자리");
            _hud.PutButton.onClick.Invoke();
            Assert.AreEqual(5000, _boot.House.Money);
            Assert.IsTrue(_placer.IsActive);
        }

        [UnityTest]
        public IEnumerator Picture_goes_from_one_wall_to_the_other()
        {
            SaveFolder.Start(5000);
            yield return Open();
            _hud.Cards[2].Button.onClick.Invoke();
            _hud.PutButton.onClick.Invoke();
            OwnedFurniture picture = _boot.House.Furniture.Single();
            Assert.AreEqual(Surface.LeftWall, picture.Surface);
            Assert.IsTrue(_room.TryGetPiece(picture, out GameObject piece));
            _placer.Begin(_boot.House, _boot.House.KindOf(picture), picture);
            DragTo(Surface.RightWall, 4, 0);
            Assert.IsTrue(_hud.PutButton.interactable);
            _hud.PutButton.onClick.Invoke();
            Assert.AreEqual(Surface.RightWall, picture.Surface);
            Bounds bounds = piece.GetComponentInChildren<MeshRenderer>().bounds;
            Assert.LessOrEqual(bounds.max.x, 0.001f);
            Assert.Greater(bounds.size.z, bounds.size.x * 4f, "오른쪽 벽과 나란하다");
        }

        [UnityTest]
        public IEnumerator Every_placed_piece_stays_inside_the_room()
        {
            SaveFolder.Start(100000);
            yield return Open();
            for (int i = 0; i < _hud.Cards.Length; i++)
            {
                FurnitureKind kind = KindAt(i);
                GameObject piece = _room.Spawn(kind);
                for (Surface surface = Surface.Floor; surface <= Surface.RightWall; surface++)
                {
                    for (int col = 0; col < House.Cols; col++)
                    {
                        for (int row = 0; row < House.RowsOf(surface); row++)
                        {
                            if (_boot.House.CanPlace(kind, null, surface, col, row))
                            {
                                HouseRoom.Place(piece, kind, surface, col, row);
                                Bounds bounds = piece.GetComponentInChildren<MeshRenderer>().bounds;
                                Assert.LessOrEqual(Mathf.Max(bounds.max.x, bounds.max.z), 0.001f, $"{kind.Id} {surface} {col},{row}");
                                Assert.GreaterOrEqual(Mathf.Min(bounds.min.x, bounds.min.z), -6.001f, $"{kind.Id} {surface} {col},{row}");
                            }
                        }
                    }
                }
                Object.DestroyImmediate(piece);
            }
        }

        private FurnitureKind KindAt(int index)
        {
            _hud.Cards[index].Button.onClick.Invoke();
            FurnitureKind kind = _placer.Kind;
            _hud.CancelButton.onClick.Invoke();
            return kind;
        }

        [UnityTest]
        public IEnumerator Damaged_save_is_kept_and_the_player_is_told()
        {
            SaveFolder.Start(1000);
            string[] files = Directory.GetFiles(GameSaves.Folder);
            foreach (string file in files)
            {
                File.WriteAllText(file, File.ReadAllText(file).Replace("\"Money\"", "\"Money").Replace("Money", "Mo"));
            }
            string[] damaged = files.Select(File.ReadAllText).ToArray();
            LogAssert.ignoreFailingMessages = true;
            yield return Open();
            Assert.AreEqual(0, _boot.House.Money);
            bool kept = Directory.GetFiles(GameSaves.Folder, "*", SearchOption.AllDirectories)
                .Any(file => damaged.Contains(File.ReadAllText(file)));
            Assert.IsTrue(kept, "망가진 파일이 어딘가에 그대로 남아 있어야 한다");
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator Dragging_furniture_does_not_allocate()
        {
            SaveFolder.Start(5000);
            yield return Open();
            _hud.Cards[0].Button.onClick.Invoke();
            var step = new Vector2(24f, 9f);
            for (int i = 0; i < 6; i++)
            {
                _placer.Drag(step);
                _placer.Drag(-step);
            }
            yield return null;
            Assert.That(() =>
            {
                for (int i = 0; i < 30; i++)
                {
                    _placer.Drag(step);
                }
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Hamster_never_stands_in_furniture()
        {
            SaveFolder.Start(100000);
            yield return Open();
            Time.timeScale = 20f;
            _hud.Cards[5].Button.onClick.Invoke();
            DragTo(Surface.Floor, 3, 2);
            _hud.PutButton.onClick.Invoke();
            var cells = new System.Collections.Generic.HashSet<(int, int)>();
            float until = Time.time + 300f;
            while (Time.time < until)
            {
                (int col, int row) = HouseRoom.CellOf(_room.Hamster.transform.position);
                Assert.IsTrue(_boot.House.IsFree(Surface.Floor, col, row), $"{col},{row}");
                cells.Add((col, row));
                yield return null;
            }
            Assert.Greater(cells.Count, 5);
        }

        [UnityTest]
        public IEnumerator Merge_money_reaches_the_house()
        {
            SaveFolder.Start(300);
            yield return SceneManager.LoadSceneAsync("Merge");
            yield return null;
            var merge = Object.FindAnyObjectByType<MergeSceneBoot>();
            var hud = Object.FindAnyObjectByType<MergeHud>();
            var run = new MergeRun(MergeConfig.Default(), new System.Random(1));
            merge.Begin(run);
            run.Merge(0);
            run.Merge(1);
            long expected = 300 + run.Earned;

            hud.Home.onClick.Invoke();
            Assert.IsTrue(hud.IsQuestionShown);
            Assert.AreEqual(0f, Time.timeScale);
            hud.StayButton.onClick.Invoke();
            Assert.IsFalse(hud.IsQuestionShown);
            Assert.AreEqual(1f, Time.timeScale);

            hud.Home.onClick.Invoke();
            hud.LeaveButton.onClick.Invoke();
            Assert.AreEqual(expected, SaveFolder.Read().Money);
            float limit = Time.realtimeSinceStartup + 20f;
            while (Object.FindAnyObjectByType<HouseSceneBoot>() == null && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }
            yield return null;
            Find();
            Assert.AreEqual(expected, _boot.House.Money);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Money_that_could_not_be_written_is_not_lost_with_the_scene()
        {
            SaveFolder.Start(1000);
            yield return SceneManager.LoadSceneAsync("Merge");
            yield return null;
            var run = new MergeRun(MergeConfig.Default(), new System.Random(1));
            Object.FindAnyObjectByType<MergeSceneBoot>().Begin(run);
            run.Merge(2);
            long expected = 1000 + run.Earned;

            // 폴더 자리에 파일이 있으면 쓸 수 없다
            string folder = GameSaves.Folder;
            System.IO.Directory.Delete(folder, true);
            System.IO.File.WriteAllText(folder, "");
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("House");
            yield return null;
            Find();
            Assert.AreEqual(expected, _boot.House.Money);
            _hud.Cards[0].Button.onClick.Invoke();
            _hud.PutButton.onClick.Invoke();
            Assert.IsTrue(_hud.IsSaveWarningShown);
            System.IO.File.Delete(folder);
        }

        [UnityTest]
        public IEnumerator Money_earned_so_far_is_written_when_the_app_goes_away()
        {
            SaveFolder.Start(0);
            yield return SceneManager.LoadSceneAsync("Merge");
            yield return null;
            var run = new MergeRun(MergeConfig.Default(), new System.Random(1));
            Object.FindAnyObjectByType<MergeSceneBoot>().Begin(run);
            run.Merge(2);
            Object.FindAnyObjectByType<UniCore.Save.SaveRunner>().SendMessage("OnApplicationPause", true);
            Assert.Greater(run.Earned, 0);
            Assert.AreEqual(run.Earned, SaveFolder.Read().Money);
        }
    }
}
