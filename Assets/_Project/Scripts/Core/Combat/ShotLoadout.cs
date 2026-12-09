using System.Collections.Generic;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 「弾が増える」強化の段階（設計書 §9 の 6）と、1回撃つときの弾の向き・位置・待ちの一覧の作り方。
    /// フロント：前に並ぶ（1 + 段階 本）／ダイアゴナル：斜め前の左右へ段階ごとに角度を広げて1組ずつ／
    /// サイド：画面の左右（←→）／リア：画面の上下（↑↓）。サイドとリアは狙う向きに関係なく向きが決まっていて、メインの弾と重なってもそのまま足す。
    /// マルチショット：全部を同じ向きでもう1回ずつ、間隔をあけて続けて撃つ。
    /// </summary>
    public sealed class ShotLoadout
    {
        public int FrontStacks { get; set; }
        public int DiagonalStacks { get; set; }
        public int SideStacks { get; set; }
        public int RearStacks { get; set; }
        public int MultiStacks { get; set; }
        /// <summary>フロントで並ぶ弾どうしの間隔。</summary>
        public float FrontSpacing { get; set; }
        /// <summary>ダイアゴナル1段階あたりの、正面からの角度（度）。</summary>
        public float DiagonalStepDegrees { get; set; }
        /// <summary>マルチショットで続けて撃つ間隔（秒）。</summary>
        public float MultiInterval { get; set; }

        /// <summary>1回撃つときの弾の数（マルチショットの分も含む）。</summary>
        public int ShotCount
        {
            get
            {
                int volley = 1 + FrontStacks + 2 * DiagonalStacks + (SideStacks > 0 ? 2 : 0) + (RearStacks > 0 ? 2 : 0);
                return volley * (1 + MultiStacks);
            }
        }

        /// <summary>aim（狙う向き）に対する弾の一覧で results を置き換える。aim が 0 のときは何も入れない。</summary>
        public void Build(Vector2 aim, List<ShotSpec> results)
        {
            results.Clear();
            if (aim.sqrMagnitude <= 0f) return;
            var forward = aim.normalized;
            var perpendicular = new Vector2(-forward.y, forward.x);
            for (int repeat = 0; repeat <= MultiStacks; repeat++)
            {
                float delay = repeat * MultiInterval;
                int front = 1 + FrontStacks;
                for (int i = 0; i < front; i++)
                {
                    float lateral = (i - (front - 1) * 0.5f) * FrontSpacing;
                    results.Add(new ShotSpec(forward, perpendicular * lateral, delay));
                }
                for (int k = 1; k <= DiagonalStacks; k++)
                {
                    results.Add(new ShotSpec(Rotate(forward, DiagonalStepDegrees * k), Vector2.zero, delay));
                    results.Add(new ShotSpec(Rotate(forward, -DiagonalStepDegrees * k), Vector2.zero, delay));
                }
                if (SideStacks > 0)
                {
                    results.Add(new ShotSpec(Vector2.left, Vector2.zero, delay));
                    results.Add(new ShotSpec(Vector2.right, Vector2.zero, delay));
                }
                if (RearStacks > 0)
                {
                    results.Add(new ShotSpec(Vector2.up, Vector2.zero, delay));
                    results.Add(new ShotSpec(Vector2.down, Vector2.zero, delay));
                }
            }
        }

        static Vector2 Rotate(Vector2 unit, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(unit.x * cos - unit.y * sin, unit.x * sin + unit.y * cos);
        }
    }
}
