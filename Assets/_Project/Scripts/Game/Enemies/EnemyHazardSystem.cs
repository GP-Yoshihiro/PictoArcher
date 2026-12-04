using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 敵が出した地面の範囲攻撃（着弾の爆発、燃える床）の Tick。EnemySystem が作って Tick を呼び、Dispose で片付ける。
    /// 出した敵が死んでも残る。予兆の間は赤い円（と飛んでいく弾）、有効の間は床の絵を出し、範囲の中にプレイヤーがいれば間隔ごとに TakeHit する。
    /// </summary>
    public sealed class EnemyHazardSystem : ITickable, IDisposable
    {
        sealed class Running
        {
            public GroundHazard Hazard;
            public HazardRequest Request;
            public AttackTelegraphView Telegraph;
            public EnemyProjectileView Shell;
            public ShotEffectView Zone;
            public bool ZoneShown;
        }

        readonly AttackTelegraphView _telegraphPrefab;
        readonly ITarget _player;
        readonly IHittable _playerBody;
        readonly List<Running> _running = new List<Running>();

        public EnemyHazardSystem(AttackTelegraphView telegraphPrefab, ITarget player, IHittable playerBody)
        {
            _telegraphPrefab = telegraphPrefab;
            _player = player;
            _playerBody = playerBody;
        }

        /// <summary>いま続いている範囲攻撃の数。</summary>
        public int Count => _running.Count;

        public void Place(in HazardRequest request)
        {
            var running = new Running
            {
                Hazard = new GroundHazard(request.TelegraphSeconds, request.ActiveSeconds, request.DamageInterval),
                Request = request,
            };
            if (request.TelegraphSeconds > 0f)
            {
                if (_telegraphPrefab != null)
                {
                    running.Telegraph = UnityEngine.Object.Instantiate(_telegraphPrefab);
                    running.Telegraph.Init();
                    running.Telegraph.ShowCircle(request.Center, request.Radius, 1f);
                }
                if (request.Shell != null && request.Shell.Prefab != null)
                {
                    running.Shell = UnityEngine.Object.Instantiate(request.Shell.Prefab);
                    running.Shell.Launch(request.ShellOrigin, (request.Center - request.ShellOrigin) / request.TelegraphSeconds, request.Shell.Visual);
                }
            }
            _running.Add(running);
        }

        public void Tick(float deltaTime)
        {
            for (int i = _running.Count - 1; i >= 0; i--)
            {
                var running = _running[i];
                int hits = running.Hazard.Tick(deltaTime);
                if (running.Hazard.Phase != GroundHazardPhase.Telegraph) EndTelegraph(running);
                if (running.Hazard.Phase == GroundHazardPhase.Active || hits > 0) ShowZone(running);
                if (hits > 0) HitPlayer(running.Request);
                if (running.Hazard.Phase == GroundHazardPhase.Finished)
                {
                    Release(running);
                    _running.RemoveAt(i);
                }
            }
        }

        void HitPlayer(in HazardRequest request)
        {
            if (!_player.IsAlive) return;
            if ((_player.Position - request.Center).sqrMagnitude > request.Radius * request.Radius) return;
            _playerBody.TakeHit(new Damage(request.Damage, request.DamageKind));
        }

        // 予兆の円と、飛んでいた弾は、有効になったら（着いたら）消す
        static void EndTelegraph(Running running)
        {
            if (running.Telegraph != null) UnityEngine.Object.Destroy(running.Telegraph.gameObject);
            running.Telegraph = null;
            if (running.Shell != null) UnityEngine.Object.Destroy(running.Shell.gameObject);
            running.Shell = null;
        }

        static void ShowZone(Running running)
        {
            if (running.ZoneShown) return;
            running.ZoneShown = true;
            var request = running.Request;
            if (request.ZonePrefab == null || request.ZoneVisual == null || request.ZoneVisual.Clip.Frames.Count == 0) return;
            running.Zone = UnityEngine.Object.Instantiate(request.ZonePrefab);
            running.Zone.Show(request.Center, 0f, new Vector2(request.Radius * 2f, request.Radius * 2f), request.ZoneVisual.Clip.Frames[0]);
            running.Zone.SetColor(request.ZoneColor);
        }

        static void Release(Running running)
        {
            EndTelegraph(running);
            if (running.Zone != null) UnityEngine.Object.Destroy(running.Zone.gameObject);
            running.Zone = null;
        }

        public void Dispose()
        {
            for (int i = 0; i < _running.Count; i++) Release(_running[i]);
            _running.Clear();
        }
    }
}
