using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class ShotLoadoutTests
    {
        static ShotLoadout New() => new ShotLoadout { FrontSpacing = 0.5f, DiagonalStepDegrees = 30f, MultiInterval = 0.1f };
        static List<ShotSpec> Build(ShotLoadout loadout, Vector2 aim)
        {
            var list = new List<ShotSpec>();
            loadout.Build(aim, list);
            return list;
        }

        [Test] public void Default_IsOneShotStraight()
        {
            var shots = Build(New(), Vector2.right);
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(1, New().ShotCount);
            Assert.AreEqual(1f, shots[0].Direction.x, 1e-5f);
            Assert.AreEqual(Vector2.zero, shots[0].Offset);
            Assert.AreEqual(0f, shots[0].Delay);
        }

        [Test] public void Front_AddsParallelShotsCenteredAcrossTheAim()
        {
            var loadout = New();
            loadout.FrontStacks = 2;
            var shots = Build(loadout, Vector2.right);
            Assert.AreEqual(3, shots.Count);
            // 向きは全部同じ。右向きなら、並ぶ方向は上下（y）
            for (int i = 0; i < 3; i++) Assert.AreEqual(1f, shots[i].Direction.x, 1e-5f);
            Assert.AreEqual(-0.5f, shots[0].Offset.y, 1e-5f);
            Assert.AreEqual(0f, shots[1].Offset.y, 1e-5f);
            Assert.AreEqual(0.5f, shots[2].Offset.y, 1e-5f);
        }

        [Test] public void Front_EvenCount_StraddlesTheCenter()
        {
            var loadout = New();
            loadout.FrontStacks = 1;
            var shots = Build(loadout, Vector2.up);
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(Mathf.Abs(shots[0].Offset.x), 0.25f, 1e-5f);
            Assert.AreEqual(-shots[0].Offset.x, shots[1].Offset.x, 1e-5f);
        }

        [Test] public void Diagonal_AddsAPairPerStack_WideningByStep()
        {
            var loadout = New();
            loadout.DiagonalStacks = 2;
            var shots = Build(loadout, Vector2.right);
            Assert.AreEqual(5, shots.Count);
            Assert.AreEqual(30f, Vector2.Angle(Vector2.right, shots[1].Direction), 1e-3f);
            Assert.AreEqual(30f, Vector2.Angle(Vector2.right, shots[2].Direction), 1e-3f);
            Assert.AreEqual(60f, Vector2.Angle(Vector2.right, shots[3].Direction), 1e-3f);
            Assert.AreEqual(60f, Vector2.Angle(Vector2.right, shots[4].Direction), 1e-3f);
            Assert.AreEqual(5, loadout.ShotCount);
        }

        static void AssertDirection(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-5f);
            Assert.AreEqual(expected.y, actual.y, 1e-5f);
        }

        [Test] public void Side_AddsScreenLeftAndRight_WhateverTheAim()
        {
            var loadout = New();
            loadout.SideStacks = 1;
            var shots = Build(loadout, new Vector2(3f, 4f));
            Assert.AreEqual(3, shots.Count);
            Assert.AreEqual(3, loadout.ShotCount);
            AssertDirection(new Vector2(0.6f, 0.8f), shots[0].Direction);
            AssertDirection(Vector2.left, shots[1].Direction);
            AssertDirection(Vector2.right, shots[2].Direction);
        }

        [Test] public void Rear_AddsScreenUpAndDown_WhateverTheAim()
        {
            var loadout = New();
            loadout.RearStacks = 1;
            var shots = Build(loadout, new Vector2(3f, -4f));
            Assert.AreEqual(3, shots.Count);
            Assert.AreEqual(3, loadout.ShotCount);
            AssertDirection(Vector2.up, shots[1].Direction);
            AssertDirection(Vector2.down, shots[2].Direction);
        }

        [Test] public void SideAndRear_AreAddedEvenWhenTheyOverlapTheMainShot()
        {
            var loadout = New();
            loadout.SideStacks = 1;
            loadout.RearStacks = 1;
            var shots = Build(loadout, Vector2.left);
            Assert.AreEqual(5, shots.Count, "メイン（左）と、左右・上下の4発");
            Assert.AreEqual(5, loadout.ShotCount);
            AssertDirection(Vector2.left, shots[0].Direction);
            AssertDirection(Vector2.left, shots[1].Direction);
            AssertDirection(Vector2.right, shots[2].Direction);
            AssertDirection(Vector2.up, shots[3].Direction);
            AssertDirection(Vector2.down, shots[4].Direction);
        }

        [Test] public void Multi_RepeatsTheWholeVolleyWithDelays()
        {
            var loadout = New();
            loadout.SideStacks = 1;
            loadout.MultiStacks = 2;
            var shots = Build(loadout, Vector2.right);
            Assert.AreEqual(9, shots.Count);
            Assert.AreEqual(9, loadout.ShotCount);
            Assert.AreEqual(0f, shots[0].Delay);
            Assert.AreEqual(0.1f, shots[3].Delay, 1e-5f);
            Assert.AreEqual(0.2f, shots[8].Delay, 1e-5f);
        }

        [Test] public void DirectionsAreUnitLength_EvenForALongAim()
        {
            var loadout = New();
            loadout.DiagonalStacks = 1;
            loadout.RearStacks = 1;
            foreach (var shot in Build(loadout, new Vector2(30f, -40f))) Assert.AreEqual(1f, shot.Direction.magnitude, 1e-4f);
        }

        [Test] public void ZeroAim_GivesNothing()
        {
            Assert.AreEqual(0, Build(New(), Vector2.zero).Count);
        }

        [Test] public void Build_ReplacesThePreviousResults()
        {
            var list = new List<ShotSpec> { new ShotSpec(Vector2.up, Vector2.zero, 0f), new ShotSpec(Vector2.up, Vector2.zero, 0f) };
            New().Build(Vector2.right, list);
            Assert.AreEqual(1, list.Count);
        }
    }
}
