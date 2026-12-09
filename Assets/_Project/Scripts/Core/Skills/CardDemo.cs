using System;
using System.Collections.Generic;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// レベルアップのカードの下で繰り返す、約1秒の実演アニメ（設計書 §9）。
    /// 実演の種類と時刻（0〜1。はみ出たら折り返す）から、その瞬間の役者の一覧を計算する。描くのは Game の CardDemoView。
    /// 舞台の座標は、真ん中が (0, 0)、横 ±HalfWidth・縦 ±HalfHeight。上が +y。
    /// t=0 と t=1 は同じ形になるので、つなぎ目なく繰り返せる。
    /// </summary>
    public static class CardDemo
    {
        public const float HalfWidth = 7f;
        public const float HalfHeight = 5f;
        public const float CharacterSize = 2f;
        public const float ShotSize = 0.6f;

        const float BigShotSize = ShotSize * 2.2f;
        const float BarHeight = 0.6f;
        const float FrameAlpha = 0.35f;
        const float ShotSpeed = 12f;
        const float VolleyStart = 0.1f;
        const float VolleyEnd = 0.75f;

        // 自機のいつもの位置（舞台の下）
        static readonly Vector2 Bottom = new Vector2(0f, -3.5f);

        public static void Sample(CardDemoPattern pattern, float t, List<CardDemoActor> into)
        {
            if (into == null) throw new ArgumentNullException(nameof(into));
            into.Clear();
            t -= Mathf.Floor(t);
            switch (pattern)
            {
                case CardDemoPattern.Heal: Heal(t, into); break;
                case CardDemoPattern.MaxHpUp: MaxHpUp(t, into); break;
                case CardDemoPattern.AttackUp: AttackUp(t, into); break;
                case CardDemoPattern.MoveSpeedUp: MoveSpeedUp(t, into); break;
                case CardDemoPattern.AttackSpeedUp: AttackSpeedUp(t, into); break;
                case CardDemoPattern.FrontShot: FrontShot(t, into); break;
                case CardDemoPattern.DiagonalShot: Volley(t, into, Bottom, 90f, 45f, 135f); break;
                case CardDemoPattern.SideShot: FixedVolley(t, into, 0f, 180f); break;
                case CardDemoPattern.RearShot: FixedVolley(t, into, 90f, 270f); break;
                case CardDemoPattern.MultiShot: MultiShot(t, into); break;
                case CardDemoPattern.WallBounce: WallBounce(t, into); break;
                case CardDemoPattern.EnemyBounce: EnemyBounce(t, into); break;
                case CardDemoPattern.Pierce: Pierce(t, into); break;
                case CardDemoPattern.Fire: Fire(t, into); break;
                case CardDemoPattern.Ice: Ice(t, into); break;
                case CardDemoPattern.Lightning: Lightning(t, into); break;
                case CardDemoPattern.Poison: Poison(t, into); break;
                case CardDemoPattern.AreaUp: AreaUp(t, into); break;
                case CardDemoPattern.Shrink: Shrink(t, into); break;
                case CardDemoPattern.DeathBlastVertical:
                case CardDemoPattern.DeathBlastHorizontal:
                case CardDemoPattern.DeathBlastRing: DeathBlast(pattern, t, into); break;
                case CardDemoPattern.DeathPull: DeathPull(t, into); break;
                case CardDemoPattern.ExpGainUp: ExpGainUp(t, into); break;
                case CardDemoPattern.Orbiter: Orbiter(t, into); break;
                case CardDemoPattern.Wildcard: Wildcard(t, into); break;
                case CardDemoPattern.Coin: Coin(t, into); break;
                default: throw new ArgumentOutOfRangeException(nameof(pattern), pattern, "Unknown card demo pattern.");
            }
        }

        // ---- 種類ごとの実演 ----

        // 自機が緑に光り、HPバーが伸びて戻る
        static void Heal(float t, List<CardDemoActor> into)
        {
            Bar(into, -4f, 3f, 8f, FrameAlpha, CardDemoTint.None);
            Bar(into, -4f, 3f, 3f + 5f * (Phase(t, 0.2f, 0.6f) - Phase(t, 0.85f, 0.95f)), 1f, CardDemoTint.Heal);
            Player(into, new Vector2(0f, -1f), 1f, 1f, t >= 0.2f && t < 0.7f ? CardDemoTint.Heal : CardDemoTint.None);
        }

        // HPバーの枠ごと長くなる
        static void MaxHpUp(float t, List<CardDemoActor> into)
        {
            float width = 6f + 3f * (Phase(t, 0.2f, 0.6f) - Phase(t, 0.85f, 0.95f));
            Bar(into, -4.5f, 3f, width, FrameAlpha, CardDemoTint.None);
            Bar(into, -4.5f, 3f, width, 1f, CardDemoTint.Heal);
            Player(into, new Vector2(0f, -1f));
        }

        // 大きな弾が敵に当たり、大きな爆発が出る
        static void AttackUp(float t, List<CardDemoActor> into)
        {
            var enemy = new Vector2(0f, 3f);
            bool hit = t >= 0.45f && t < 0.6f;
            Player(into, Bottom);
            Enemy(into, enemy, 1f, hit ? CardDemoTint.Bright : CardDemoTint.None);
            ShotBetween(into, Bottom, enemy, t, 0.1f, 0.45f, BigShotSize, CardDemoTint.None);
            HitBlast(into, enemy, t, 0.45f, 0.6f, 2.5f, CardDemoTint.Bright);
        }

        // 自機が速く横切り、残像が出る
        static void MoveSpeedUp(float t, List<CardDemoActor> into)
        {
            float x = RunnerX(t);
            for (int k = 3; k >= 1; k--)
            {
                float trail = RunnerX(t - 0.025f * k);
                if (Mathf.Abs(trail - x) > 0.3f) Player(into, new Vector2(trail, -1f), 1f, 0.5f - 0.12f * k);
            }
            Player(into, new Vector2(x, -1f));
        }

        static float RunnerX(float t) => -5f + 10f * (Phase(t, 0.1f, 0.45f) - Phase(t, 0.55f, 0.9f));

        // 左はふつう、右は短い間隔で弾が続く
        static void AttackSpeedUp(float t, List<CardDemoActor> into)
        {
            var left = new Vector2(-3.5f, -3.5f);
            var right = new Vector2(3.5f, -3.5f);
            Player(into, left);
            Player(into, right);
            Stream(into, left, t, 0.25f);
            Stream(into, right, t, 0.125f);
        }

        // 一定の間隔で撃ち続ける弾（間隔は 1 を割り切る値）
        static void Stream(List<CardDemoActor> into, Vector2 from, float t, float interval)
        {
            const float life = 0.45f;
            int count = Mathf.RoundToInt(1f / interval);
            for (int i = 0; i < count; i++)
            {
                float age = Wrap(t - (0.03f + i * interval));
                if (age < life) Shot(into, from + Vector2.up * (15f * age), 90f, ShotSize, CardDemoTint.None);
            }
        }

        // 前に並んで弾が飛ぶ
        static void FrontShot(float t, List<CardDemoActor> into)
        {
            Player(into, Bottom);
            for (int i = -1; i <= 1; i++)
                ShotFlying(into, Bottom + new Vector2(0.8f * i, 0f), 90f, ShotSpeed, t, VolleyStart, VolleyEnd, ShotSize, CardDemoTint.None);
        }

        // 自機から、決まった向きへ一度に弾が飛ぶ（斜め・横・後ろ）
        // third が NaN なら2発（毎フレーム配列を作らないように、向きは引数で受ける）
        static void Volley(float t, List<CardDemoActor> into, Vector2 from, float first, float second, float third = float.NaN)
        {
            Player(into, from);
            ShotFlying(into, from, first, ShotSpeed, t, VolleyStart, VolleyEnd, ShotSize, CardDemoTint.None);
            ShotFlying(into, from, second, ShotSpeed, t, VolleyStart, VolleyEnd, ShotSize, CardDemoTint.None);
            if (!float.IsNaN(third)) ShotFlying(into, from, third, ShotSpeed, t, VolleyStart, VolleyEnd, ShotSize, CardDemoTint.None);
        }

        // 斜め上の敵へメインの弾、それとは関係なく画面に対して決まった2つの向きにも撃つ（サイド ←→、リア ↑↓）
        static void FixedVolley(float t, List<CardDemoActor> into, float fixedA, float fixedB)
        {
            var from = new Vector2(-1.5f, -2f);
            Enemy(into, from + new Vector2(4f, 4f), 1f, CardDemoTint.None);
            Volley(t, into, from, 45f, fixedA, fixedB);
        }

        // 同じ向きに続けて2発
        static void MultiShot(float t, List<CardDemoActor> into)
        {
            Player(into, Bottom);
            ShotFlying(into, Bottom, 90f, ShotSpeed, t, VolleyStart, VolleyEnd, ShotSize, CardDemoTint.None);
            ShotFlying(into, Bottom, 90f, ShotSpeed, t, VolleyStart + 0.08f, VolleyEnd + 0.08f, ShotSize, CardDemoTint.None);
        }

        // 弾が舞台の端（壁）で跳ね返る
        static void WallBounce(float t, List<CardDemoActor> into)
        {
            const float wall = 6f;
            Bar(into, -6.65f, 0f, 0.3f, 2f * HalfHeight, 0.5f, CardDemoTint.None);
            Bar(into, 6.35f, 0f, 0.3f, 2f * HalfHeight, 0.5f, CardDemoTint.None);
            Player(into, Bottom);
            if (t < 0.1f || t >= 0.8f) return;
            var p = Bottom + Direction(45f) * (16f * (t - 0.1f));
            bool bounced = p.x > wall;
            if (bounced) p.x = 2f * wall - p.x;
            Shot(into, p, bounced ? 135f : 45f, ShotSize, CardDemoTint.None);
        }

        // 弾が敵に当たり、別の敵へ折れ曲がって飛ぶ
        static void EnemyBounce(float t, List<CardDemoActor> into)
        {
            var first = new Vector2(-2.5f, 1f);
            var second = new Vector2(3f, 3.5f);
            Player(into, Bottom);
            Enemy(into, first, 1f, t >= 0.35f && t < 0.45f ? CardDemoTint.Bright : CardDemoTint.None);
            Enemy(into, second, 1f, t >= 0.62f && t < 0.72f ? CardDemoTint.Bright : CardDemoTint.None);
            ShotBetween(into, Bottom, first, t, 0.1f, 0.35f, ShotSize, CardDemoTint.None);
            ShotBetween(into, first, second, t, 0.38f, 0.62f, ShotSize, CardDemoTint.None);
            HitBlast(into, first, t, 0.35f, 0.45f, 1.2f, CardDemoTint.None);
            HitBlast(into, second, t, 0.62f, 0.72f, 1.2f, CardDemoTint.None);
        }

        // 弾が敵を2体すり抜ける
        static void Pierce(float t, List<CardDemoActor> into)
        {
            bool flying = t >= 0.1f && t < 0.75f;
            float shotY = Bottom.y + 13f * (t - 0.1f);
            Player(into, Bottom);
            for (int i = 0; i < 2; i++)
            {
                var enemy = new Vector2(0f, i == 0 ? 0.5f : 3f);
                bool hit = flying && Mathf.Abs(shotY - enemy.y) < 0.8f;
                Enemy(into, enemy, 1f, hit ? CardDemoTint.Bright : CardDemoTint.None);
            }
            if (flying) Shot(into, new Vector2(0f, shotY), 90f, ShotSize, CardDemoTint.None);
        }

        // 当たった敵が橙に点滅する
        static void Fire(float t, List<CardDemoActor> into)
        {
            var enemy = new Vector2(0f, 1.5f);
            bool burning = t >= 0.3f && t < 0.85f && Mathf.FloorToInt((t - 0.3f) / 0.08f) % 2 == 0;
            Player(into, Bottom);
            Enemy(into, enemy, 1f, burning ? CardDemoTint.Fire : CardDemoTint.None);
            ShotBetween(into, Bottom, enemy, t, 0.1f, 0.3f, ShotSize, CardDemoTint.None);
            HitBlast(into, enemy, t, 0.3f, 0.4f, 1.6f, CardDemoTint.Fire);
        }

        // 当たった敵が青くなり、遅くなる
        static void Ice(float t, List<CardDemoActor> into)
        {
            const float hitTime = 0.3f;
            var hitAt = new Vector2(0f, 1.8f);
            float y = t < hitTime ? 4.5f - 9f * t : hitAt.y - 1.2f * (t - hitTime);
            float alpha = Phase(t, 0f, 0.06f) * (1f - Phase(t, 0.9f, 0.96f));
            Player(into, Bottom);
            Enemy(into, new Vector2(0f, y), alpha, t >= hitTime ? CardDemoTint.Ice : CardDemoTint.None);
            ShotBetween(into, Bottom, hitAt, t, 0.1f, hitTime, ShotSize, CardDemoTint.None);
            HitBlast(into, hitAt, t, hitTime, 0.4f, 1.6f, CardDemoTint.Ice);
        }

        // 当たった敵から、隣の敵へ稲妻がつながる
        static void Lightning(float t, List<CardDemoActor> into)
        {
            var hit = new Vector2(0f, 1.5f);
            var left = new Vector2(-4.5f, 3.5f);
            var right = new Vector2(4.5f, 3f);
            bool shocking = t >= 0.3f && t < 0.55f;
            var tint = shocking ? CardDemoTint.Lightning : CardDemoTint.None;
            Player(into, Bottom);
            Enemy(into, hit, 1f, shocking ? CardDemoTint.Bright : CardDemoTint.None);
            Enemy(into, left, 1f, tint);
            Enemy(into, right, 1f, tint);
            ShotBetween(into, Bottom, hit, t, 0.1f, 0.3f, ShotSize, CardDemoTint.None);
            if (!shocking) return;
            Bolt(into, hit, left);
            Bolt(into, hit, right);
        }

        // 当たるたびに、毒のしるしが重なる
        static void Poison(float t, List<CardDemoActor> into)
        {
            var enemy = new Vector2(0f, 1.5f);
            int stacks = 0;
            for (int i = 0; i < 3; i++)
                if (t < 0.88f && t >= PoisonShotStart(i) + 0.15f) stacks++;
            Player(into, Bottom);
            Enemy(into, enemy, 1f, stacks > 0 ? CardDemoTint.Poison : CardDemoTint.None);
            for (int i = 0; i < 3; i++)
            {
                float start = PoisonShotStart(i);
                ShotBetween(into, Bottom, enemy, t, start, start + 0.15f, ShotSize, CardDemoTint.None);
            }
            for (int i = 0; i < stacks; i++)
                Add(into, CardDemoRole.Blast, enemy + new Vector2(-0.8f + 0.8f * i, 1.5f), Vector2.one * 0.6f, 0f, 1f, CardDemoTint.Poison);
        }

        static float PoisonShotStart(int i) => 0.08f + 0.2f * i;

        // 弾がふくらむ（ふつう → 大きい）
        static void AreaUp(float t, List<CardDemoActor> into)
        {
            Player(into, Bottom);
            ShotFlying(into, Bottom, 90f, 8.5f / 0.4f, t, 0.05f, 0.45f, ShotSize, CardDemoTint.None);
            ShotFlying(into, Bottom, 90f, 8.5f / 0.4f, t, 0.5f, 0.9f, BigShotSize, CardDemoTint.None);
        }

        // 自機が小さくなる
        static void Shrink(float t, List<CardDemoActor> into)
            => Player(into, new Vector2(0f, -0.5f), 1f - 0.45f * (Phase(t, 0.2f, 0.5f) - Phase(t, 0.85f, 0.95f)));

        // 敵が倒れ、その位置から縦／横／円の爆発が広がる
        static void DeathBlast(CardDemoPattern pattern, float t, List<CardDemoActor> into)
        {
            var target = new Vector2(0f, 0.5f);
            bool caught = t >= 0.42f && t < 0.6f;
            var tint = caught ? CardDemoTint.Bright : CardDemoTint.None;
            Player(into, Bottom);
            KilledEnemy(into, target, t);
            switch (pattern)
            {
                case CardDemoPattern.DeathBlastVertical:
                    Enemy(into, new Vector2(0f, 3.8f), 1f, tint);
                    break;
                case CardDemoPattern.DeathBlastHorizontal:
                    Enemy(into, new Vector2(-4.5f, 0.5f), 1f, tint);
                    Enemy(into, new Vector2(4.5f, 0.5f), 1f, tint);
                    break;
                default:
                    Enemy(into, new Vector2(-2.8f, 2.5f), 1f, tint);
                    Enemy(into, new Vector2(2.8f, 2.5f), 1f, tint);
                    break;
            }
            ShotBetween(into, Bottom, target, t, 0.1f, 0.3f, ShotSize, CardDemoTint.None);
            if (t < 0.3f || t >= 0.7f) return;
            float grow = Phase(t, 0.3f, 0.5f);
            Vector2 size;
            switch (pattern)
            {
                case CardDemoPattern.DeathBlastVertical: size = new Vector2(1.4f, 1f + 8f * grow); break;
                case CardDemoPattern.DeathBlastHorizontal: size = new Vector2(1f + 12f * grow, 1.4f); break;
                default: size = Vector2.one * (1f + 5f * grow); break;
            }
            Add(into, CardDemoRole.Blast, target, size, 0f, 1f - Phase(t, 0.55f, 0.7f), CardDemoTint.None);
        }

        // 敵が倒れた位置へ、周りの敵が寄る
        static void DeathPull(float t, List<CardDemoActor> into)
        {
            var target = new Vector2(0f, 1f);
            Player(into, Bottom);
            KilledEnemy(into, target, t);
            float pull = Phase(t, 0.35f, 0.7f);
            float alpha = 1f - Phase(t, 0.78f, 0.86f) + Phase(t, 0.9f, 0.98f);
            for (int i = 0; i < 3; i++)
            {
                var start = i == 0 ? new Vector2(-5f, 3.5f) : i == 1 ? new Vector2(5f, 2.5f) : new Vector2(4.5f, -1.5f);
                var end = target + (start - target).normalized * 1.6f;
                Enemy(into, t >= 0.86f ? start : Vector2.Lerp(start, end, pull), alpha, CardDemoTint.None);
            }
            ShotBetween(into, Bottom, target, t, 0.1f, 0.3f, ShotSize, CardDemoTint.None);
            if (t >= 0.3f && t < 0.8f)
                Add(into, CardDemoRole.PullRing, target, Vector2.one * 4f, -720f * t, 1f - Phase(t, 0.7f, 0.8f), CardDemoTint.None);
        }

        // 黄色の粒が自機へ集まり、経験値バーが速く伸びる
        static void ExpGainUp(float t, List<CardDemoActor> into)
        {
            var player = new Vector2(0f, -3f);
            Bar(into, -4f, 4.3f, 8f, FrameAlpha, CardDemoTint.None);
            Bar(into, -4f, 4.3f, 0.5f + 7.5f * Phase(t, 0.2f, 0.65f) - 7.5f * Phase(t, 0.88f, 0.96f), 1f, CardDemoTint.Gold);
            Player(into, player);
            for (int i = 0; i < 6; i++)
            {
                var start = OrbStart(i);
                if (t >= 0.88f)
                {
                    Add(into, CardDemoRole.Experience, start, Vector2.one * 0.8f, 0f, Phase(t, 0.88f, 0.96f), CardDemoTint.None);
                    continue;
                }
                float p = Phase(t, 0.12f + 0.05f * i, 0.37f + 0.05f * i);
                if (p < 1f) Add(into, CardDemoRole.Experience, Vector2.Lerp(start, player, p), Vector2.one * 0.8f, 0f, 1f, CardDemoTint.None);
            }
        }

        static Vector2 OrbStart(int i)
        {
            switch (i)
            {
                case 0: return new Vector2(-5f, 3f);
                case 1: return new Vector2(-2f, 4f);
                case 2: return new Vector2(2f, 3.5f);
                case 3: return new Vector2(5f, 2.5f);
                case 4: return new Vector2(-4f, 0.5f);
                default: return new Vector2(4f, 0f);
            }
        }

        // 小型機が自機の周りを回り、敵を撃つ
        static void Orbiter(float t, List<CardDemoActor> into)
        {
            const float life = 0.2f;
            var player = new Vector2(0f, -1.5f);
            var enemy = new Vector2(0f, 3.8f);
            bool hit = false;
            for (int i = 0; i < 3; i++)
            {
                float age = Wrap(t - OrbiterFireTime(i));
                if (age >= life && age < life + 0.06f) hit = true;
            }
            Player(into, player);
            Enemy(into, enemy, 1f, hit ? CardDemoTint.Bright : CardDemoTint.None);
            Add(into, CardDemoRole.Orbiter, OrbiterAt(player, t), Vector2.one, 0f, 1f, CardDemoTint.None);
            for (int i = 0; i < 3; i++)
            {
                float fire = OrbiterFireTime(i);
                float age = Wrap(t - fire);
                if (age >= life) continue;
                var from = OrbiterAt(player, fire);
                var to = enemy - Vector2.up * 0.6f;
                Shot(into, Vector2.Lerp(from, to, age / life), Angle(to - from), 0.4f, CardDemoTint.None);
            }
        }

        static float OrbiterFireTime(int i) => 0.05f + i / 3f;
        static Vector2 OrbiterAt(Vector2 player, float t) => player + Direction(360f * t + 90f) * 2.4f;

        // 【仮】自機の周りに紫の光が回る（ワイルドカードは重み0で今は出ない）
        static void Wildcard(float t, List<CardDemoActor> into)
        {
            var player = new Vector2(0f, -0.5f);
            Player(into, player);
            for (int k = 0; k < 4; k++)
            {
                float size = 0.6f + 0.2f * Mathf.Sin(2f * Mathf.PI * (2f * t + k / 4f));
                Add(into, CardDemoRole.Shot, player + Direction(360f * t + 90f * k) * 2.2f, Vector2.one * size, 0f, 1f, CardDemoTint.Rare);
            }
        }

        // コインが跳ねて出る（強化が尽きたときのカード）
        static void Coin(float t, List<CardDemoActor> into)
        {
            var from = new Vector2(0f, -2.5f);
            Player(into, Bottom);
            float alpha = 1f - Phase(t, 0.82f, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                float start = 0.1f + 0.08f * i;
                if (t < start) continue;
                float p = Phase(t, start, start + 0.4f);
                var at = from + new Vector2(3f * (i - 1) * p, 16f * p * (1f - p));
                Add(into, CardDemoRole.Coin, at, Vector2.one, 0f, alpha, CardDemoTint.None);
            }
        }

        // ---- 部品 ----

        // 弾が当たって倒れる敵（0.3 で消え、0.85〜0.95 で戻る）
        static void KilledEnemy(List<CardDemoActor> into, Vector2 at, float t)
            => Enemy(into, at, 1f - Phase(t, 0.3f, 0.4f) + Phase(t, 0.85f, 0.95f), CardDemoTint.None);

        static void Player(List<CardDemoActor> into, Vector2 at, float scale = 1f, float alpha = 1f, CardDemoTint tint = CardDemoTint.None)
            => Add(into, CardDemoRole.Player, at, Vector2.one * (CharacterSize * scale), 0f, alpha, tint);

        static void Enemy(List<CardDemoActor> into, Vector2 at, float alpha, CardDemoTint tint)
            => Add(into, CardDemoRole.Enemy, at, Vector2.one * CharacterSize, 0f, alpha, tint);

        // 弾の絵は上向きなので、進む向きから 90° 引いて回す
        static void Shot(List<CardDemoActor> into, Vector2 at, float travelDegrees, float size, CardDemoTint tint)
            => Add(into, CardDemoRole.Shot, at, Vector2.one * size, travelDegrees - 90f, 1f, tint);

        static void ShotFlying(List<CardDemoActor> into, Vector2 from, float degrees, float speed, float t, float start, float end, float size, CardDemoTint tint)
        {
            if (t < start || t >= end) return;
            Shot(into, from + Direction(degrees) * (speed * (t - start)), degrees, size, tint);
        }

        static void ShotBetween(List<CardDemoActor> into, Vector2 from, Vector2 to, float t, float start, float end, float size, CardDemoTint tint)
        {
            if (t < start || t >= end) return;
            Shot(into, Vector2.Lerp(from, to, (t - start) / (end - start)), Angle(to - from), size, tint);
        }

        // 当たったところに小さな爆発（広がりながら消える）
        static void HitBlast(List<CardDemoActor> into, Vector2 at, float t, float start, float end, float size, CardDemoTint tint)
        {
            if (t < start || t >= end) return;
            float p = Phase(t, start, end);
            Add(into, CardDemoRole.Blast, at, Vector2.one * (size * (0.6f + 0.4f * p)), 0f, 1f - p, tint);
        }

        // 2点の間の稲妻。大きさの x が長さ、y が太さ。角度は右向きが 0
        static void Bolt(List<CardDemoActor> into, Vector2 from, Vector2 to)
            => Add(into, CardDemoRole.Bolt, (from + to) / 2f, new Vector2(Vector2.Distance(from, to), 0.5f), Angle(to - from), 1f, CardDemoTint.Lightning);

        static void Bar(List<CardDemoActor> into, float left, float y, float width, float alpha, CardDemoTint tint)
            => Bar(into, left, y, width, BarHeight, alpha, tint);

        static void Bar(List<CardDemoActor> into, float left, float y, float width, float height, float alpha, CardDemoTint tint)
            => Add(into, CardDemoRole.Bar, new Vector2(left + width / 2f, y), new Vector2(width, height), 0f, alpha, tint);

        // 見えないもの・舞台の外のものは入れない
        static void Add(List<CardDemoActor> into, CardDemoRole role, Vector2 at, Vector2 size, float angle, float alpha, CardDemoTint tint)
        {
            if (alpha <= 0f) return;
            if (Mathf.Abs(at.x) > HalfWidth || Mathf.Abs(at.y) > HalfHeight) return;
            into.Add(new CardDemoActor(role, at, size, angle, Mathf.Min(alpha, 1f), tint));
        }

        static float Phase(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));
        static float Wrap(float t) => t - Mathf.Floor(t);
        static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        static Vector2 Direction(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
