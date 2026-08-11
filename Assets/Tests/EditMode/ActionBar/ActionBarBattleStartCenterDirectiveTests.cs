using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class ActionBarBattleStartCenterDirectiveTests
    {
        private const float BarWidth = 1080f;
        private const float MinimumGap = 40f;
        private const float MinimumTapTarget = 120f;
        private const float MinimumMargin = 30f;

        private readonly struct Slot
        {
            public Slot(string name, float x, float width, float height)
            {
                Name = name;
                X = x;
                Width = width;
                Height = height;
            }

            public string Name { get; }
            public float X { get; }
            public float Width { get; }
            public float Height { get; }
            public float Left => X - Width * 0.5f;
            public float Right => X + Width * 0.5f;
        }

        [Test]
        public void test_actionbar_slots_do_not_overlap()
        {
            var slots = Slots();
            for (var i = 0; i < slots.Count - 1; i++)
            {
                Assert.That(slots[i].Right, Is.LessThanOrEqualTo(slots[i + 1].Left),
                    slots[i].Name + " overlaps " + slots[i + 1].Name);
            }
        }

        [Test]
        public void test_actionbar_min_gap_is_at_least_40()
        {
            var slots = Slots();
            for (var i = 0; i < slots.Count - 1; i++)
            {
                Assert.That(slots[i + 1].Left - slots[i].Right, Is.GreaterThanOrEqualTo(MinimumGap),
                    slots[i].Name + " -> " + slots[i + 1].Name);
            }
        }

        [Test]
        public void test_actionbar_battle_start_is_centered()
        {
            var start = FindSlot("START WAVE");
            Assert.That(start.X, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void test_actionbar_gaps_around_battle_start_are_equal()
        {
            var roll = FindSlot("ROLL TOWER");
            var start = FindSlot("START WAVE");
            var gamble = FindSlot("GAMBLE 40");
            Assert.That(start.Left - roll.Right, Is.EqualTo(gamble.Left - start.Right).Within(0.001f));
        }

        [Test]
        public void test_actionbar_fits_in_bar_width()
        {
            var slots = Slots();
            var halfWidth = BarWidth * 0.5f;
            Assert.That(slots[0].Left, Is.GreaterThanOrEqualTo(-halfWidth));
            Assert.That(slots[slots.Count - 1].Right, Is.LessThanOrEqualTo(halfWidth));
            Assert.That(slots[0].Left + halfWidth, Is.GreaterThanOrEqualTo(MinimumMargin));
            Assert.That(halfWidth - slots[slots.Count - 1].Right, Is.GreaterThanOrEqualTo(MinimumMargin));
        }

        [Test]
        public void test_actionbar_tap_targets_meet_minimum()
        {
            foreach (var slot in Slots())
            {
                Assert.That(slot.Width, Is.GreaterThanOrEqualTo(MinimumTapTarget), slot.Name + " width");
                Assert.That(slot.Height, Is.GreaterThanOrEqualTo(MinimumTapTarget), slot.Name + " height");
            }
        }

        private static Slot FindSlot(string name)
        {
            foreach (var slot in Slots())
            {
                if (slot.Name == name)
                {
                    return slot;
                }
            }

            Assert.Fail("Missing action-bar slot: " + name);
            return default;
        }

        private static List<Slot> Slots()
        {
            var values = ChaosDiceRuntimeUI.InGameHudActionSlots;
            var slots = new List<Slot>(values.Length);
            foreach (var value in values)
            {
                slots.Add(new Slot(value.Name, value.X, value.Width, value.Height));
            }

            return slots;
        }
    }
}
