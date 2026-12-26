using System;
using System.Collections.Generic;
using System.Linq;
using Hamster.Rules;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using UnityEngine.TestTools.Constraints;

namespace Hamster.EditTests
{
    public sealed class HouseTests
    {
        private static readonly FurnitureKind Chair = new FurnitureKind("chair", 800, false, 1, 1);
        private static readonly FurnitureKind Bed = new FurnitureKind("bed", 3000, false, 2, 4);
        private static readonly FurnitureKind Picture = new FurnitureKind("picture", 1200, true, 2, 1);
        private static readonly FurnitureKind[] Kinds = { Chair, Bed, Picture };

        private static House Open(long money, out GameSave save, params OwnedFurniture[] furniture)
        {
            save = new GameSave { Money = money, Furniture = furniture.ToList() };
            return new House(save, Kinds);
        }

        [Test]
        public void Buying_takes_the_price_and_places_the_furniture()
        {
            House house = Open(1000, out GameSave save);
            int changed = 0;
            house.Changed += () => changed++;
            Assert.IsTrue(house.TryBuy(Chair, Surface.Floor, 3, 2));
            Assert.AreEqual(200, save.Money);
            Assert.AreEqual(1, changed);
            OwnedFurniture item = save.Furniture.Single();
            Assert.AreEqual(("chair", Surface.Floor, 3, 2), (item.Kind, item.Surface, item.Col, item.Row));
        }

        [Test]
        public void Nothing_changes_without_enough_money_or_a_free_place()
        {
            House house = Open(799, out GameSave save);
            Assert.IsFalse(house.TryBuy(Chair, Surface.Floor, 3, 2));
            Assert.AreEqual(799, save.Money);
            save.Money = 10000;
            Assert.IsTrue(house.TryBuy(Bed, Surface.Floor, 3, 0));
            Assert.IsFalse(house.TryBuy(Chair, Surface.Floor, 4, 3));
            Assert.AreEqual(7000, save.Money);
            Assert.AreEqual(1, save.Furniture.Count);
        }

        [TestCase(Surface.Floor, -1, 0, false)]
        [TestCase(Surface.Floor, 5, 0, false, Description = "오른쪽으로 한 칸 나간다")]
        [TestCase(Surface.Floor, 4, 3, false, Description = "앞으로 한 칸 나간다")]
        [TestCase(Surface.Floor, 4, 0, false, Description = "우편함과 겹친다")]
        [TestCase(Surface.Floor, 3, 0, true)]
        [TestCase(Surface.LeftWall, 0, 0, false)]
        [TestCase(Surface.Stored, 0, 0, false)]
        public void Floor_furniture_fits_only_on_free_floor(Surface surface, int col, int row, bool expected)
        {
            Assert.AreEqual(expected, Open(0, out _).CanPlace(Bed, null, surface, col, row));
        }

        [TestCase(Surface.LeftWall, 4, 2, true)]
        [TestCase(Surface.LeftWall, 5, 0, false)]
        [TestCase(Surface.LeftWall, 0, 3, false)]
        [TestCase(Surface.RightWall, 0, 0, true)]
        [TestCase(Surface.RightWall, 0, 1, false, Description = "창문과 겹친다")]
        [TestCase(Surface.Floor, 0, 0, false)]
        public void Wall_decoration_fits_only_on_free_wall(Surface surface, int col, int row, bool expected)
        {
            Assert.AreEqual(expected, Open(0, out _).CanPlace(Picture, null, surface, col, row));
        }

        [Test]
        public void Moving_may_overlap_its_own_old_place()
        {
            House house = Open(3000, out GameSave save);
            house.TryBuy(Bed, Surface.Floor, 3, 0);
            Assert.IsTrue(house.TryPlace(save.Furniture[0], Surface.Floor, 2, 0));
            Assert.AreEqual(2, save.Furniture[0].Col);
            Assert.AreEqual(0, save.Money);
        }

        [Test]
        public void Stored_furniture_frees_its_place_and_comes_back_for_free()
        {
            House house = Open(800, out GameSave save);
            house.TryBuy(Chair, Surface.Floor, 3, 2);
            house.Store(save.Furniture[0]);
            Assert.IsTrue(house.IsFree(Surface.Floor, 3, 2));
            Assert.AreEqual(1, house.CountStored(Chair));
            Assert.IsTrue(house.TryPlace(house.FindStored(Chair), Surface.Floor, 0, 0));
            Assert.AreEqual(0, house.CountStored(Chair));
            Assert.AreEqual(1, save.Furniture.Count);
        }

        [Test]
        public void Saved_furniture_that_no_longer_fits_goes_to_storage()
        {
            var first = new OwnedFurniture { Kind = "bed", Surface = Surface.Floor, Col = 3, Row = 0 };
            var overlapping = new OwnedFurniture { Kind = "chair", Surface = Surface.Floor, Col = 3, Row = 0 };
            var outside = new OwnedFurniture { Kind = "chair", Surface = Surface.Floor, Col = 9, Row = -3 };
            var unknown = new OwnedFurniture { Kind = "piano", Surface = Surface.Floor, Col = 0, Row = 0 };
            House house = Open(0, out GameSave save, first, overlapping, outside, unknown);
            Assert.AreEqual(Surface.Floor, first.Surface);
            Assert.AreEqual(2, house.CountStored(Chair));
            Assert.AreEqual(4, save.Furniture.Count);
            Assert.IsTrue(house.IsFree(Surface.Floor, 0, 0));
        }

        [Test]
        public void One_floor_cell_is_always_left_for_the_hamster()
        {
            House house = Open(1000000, out _);
            for (int cell = 0; cell < House.Cols * House.FloorRows; cell++)
            {
                house.TryBuy(Chair, Surface.Floor, cell % House.Cols, cell / House.Cols);
            }
            int free = 0;
            for (int cell = 0; cell < House.Cols * House.FloorRows; cell++)
            {
                free += house.IsFree(Surface.Floor, cell % House.Cols, cell / House.Cols) ? 1 : 0;
            }
            Assert.AreEqual(1, free);
            Assert.IsFalse(house.FindSpot(Chair, null, out _, out _, out _));
            (int col, int row) = house.FindStand(0, 0);
            Assert.IsTrue(house.IsFree(Surface.Floor, col, row));
        }

        [Test]
        public void Hamster_leaves_a_closed_corner_for_the_open_floor()
        {
            House house = Open(3000, out _);
            Assert.AreEqual((5, 4), house.FindStand(5, 4));

            // 침대가 (5, 3)부터 (5, 5)까지를 막는다
            Assert.IsTrue(house.TryBuy(Bed, Surface.Floor, 3, 2));
            (int col, int row) = house.FindStand(5, 4);
            Assert.IsFalse(col == 5 && row >= 3, $"{col},{row}");
            Assert.AreEqual((0, 0), house.FindStand(0, 0));
        }

        [Test]
        public void Furniture_from_another_version_keeps_its_place()
        {
            Open(0, out GameSave save, new OwnedFurniture { Kind = "piano", Surface = Surface.Floor, Col = 2, Row = 1 });
            Assert.AreEqual(Surface.Floor, save.Furniture[0].Surface);
        }

        [Test]
        public void Hamster_walks_only_over_free_neighbouring_cells()
        {
            House house = Open(100000, out _);
            house.TryBuy(Bed, Surface.Floor, 2, 0);
            house.TryBuy(Chair, Surface.Floor, 4, 4);
            var random = new Random(1);
            var path = new List<(int Col, int Row)>();
            (int Col, int Row) at = (3, 4);
            var visited = new HashSet<(int, int)>();
            for (int i = 0; i < 200; i++)
            {
                house.FindWalk(at.Col, at.Row, random, path);
                Assert.IsNotEmpty(path);
                foreach ((int Col, int Row) next in path)
                {
                    Assert.AreEqual(1, Math.Abs(next.Col - at.Col) + Math.Abs(next.Row - at.Row));
                    Assert.IsTrue(house.IsFree(Surface.Floor, next.Col, next.Row));
                    at = next;
                }
                visited.Add(at);
            }
            Assert.Greater(visited.Count, 10);
        }

        [Test]
        public void Finding_a_walk_does_not_allocate()
        {
            House house = Open(100000, out _);
            house.TryBuy(Bed, Surface.Floor, 2, 0);
            var random = new Random(1);
            var path = new List<(int Col, int Row)>(House.Cols * House.FloorRows);
            house.FindWalk(3, 4, random, path);
            Assert.That(() => house.FindWalk(3, 4, random, path), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Earning_never_overflows_or_goes_down()
        {
            var save = new GameSave { Money = long.MaxValue - 5 };
            save.Earn(10);
            Assert.AreEqual(long.MaxValue, save.Money);
            Assert.Throws<ArgumentOutOfRangeException>(() => save.Earn(-1));
        }
    }
}
