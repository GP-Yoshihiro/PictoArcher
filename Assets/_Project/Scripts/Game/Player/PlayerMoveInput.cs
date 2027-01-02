using System;
using PictoArcher.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PictoArcher.Game
{
    /// <summary>
    /// キーボード（WASD と矢印）と、マウス・タッチを読む。キーボードを優先する。
    /// 指の使い方は2つ（設定画面で選ぶ）：指の追従（FingerFollower）と、触れた所に出るコントロールパッド（MovePad）。
    /// どちらも、押した最初のフレームは動かない（瞬間移動しない）。
    /// 入力は PlayerSystem の Tick の中で読む（action.performed は使わない）。
    /// </summary>
    public sealed class PlayerMoveInput : IMoveInput, IMovePadStatus
    {
        readonly BoardScale _scale;
        readonly PlayerStats _stats;
        readonly FingerFollower _follower = new FingerFollower();
        readonly MovePad _pad = new MovePad();
        ControlMode _mode;
        bool _touching;
        Vector2 _lastPointer;   // ピクセル。押したまま画面の大きさが変わっても、動いたことにしない

        /// <summary>scale は画面の 1 ピクセルが盤面の何ユニットか（GameContext.BoardScale）。stats からは追従とパッドの調整値を読む。</summary>
        public PlayerMoveInput(BoardScale scale, PlayerStats stats, ControlMode mode)
        {
            _scale = scale ?? throw new ArgumentNullException(nameof(scale));
            _stats = stats != null ? stats : throw new ArgumentNullException(nameof(stats));
            _mode = mode;
        }

        public bool IsPadHeld => _pad.IsHeld;
        public Vector2 PadCenterPixels => _pad.Center / _scale.WorldUnitsPerPixel;
        public Vector2 PadKnobPixels => _pad.Knob / _scale.WorldUnitsPerPixel;
        public float PadRadiusPixels => _stats.PadRadius / _scale.WorldUnitsPerPixel;

        /// <summary>
        /// 操作方法を決めて、指を離したことにする。カード選びや重ねシーンの間は ReadMove が呼ばれないので、
        /// その間の指の動きで動き出さないように、止まるときに呼ぶ。押したままなら、次に読んだ所から始め直す。
        /// </summary>
        public void Restart(ControlMode mode)
        {
            _mode = mode;
            Release();
        }

        public Vector2 ReadMove(float sensitivity, float maxSpeed, float deltaTime)
        {
            var finger = ReadFinger(sensitivity, maxSpeed, deltaTime);
            return MoveVectorResolver.Resolve(ReadKeyboard(), finger);
        }

        Vector2 ReadFinger(float sensitivity, float maxSpeed, float deltaTime)
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                Release();
                return Vector2.zero;
            }

            // 盤面のユニットにそろえてから計算する（画面の大きさが違っても同じ動きになる）
            Vector2 pixels = pointer.position.ReadValue();
            var current = pixels * _scale.WorldUnitsPerPixel;
            // 読まれない間に離して押し直すと _touching だけでは気づけないので、押したフレームかどうかも見る
            bool starting = !_touching || pointer.press.wasPressedThisFrame;
            var moved = (pixels - _lastPointer) * _scale.WorldUnitsPerPixel;
            _touching = true;
            _lastPointer = pixels;
            if (starting)
            {
                _follower.Reset();
                if (_mode == ControlMode.Pad) _pad.Press(current);
                return Vector2.zero;
            }

            if (_mode != ControlMode.Pad) return _follower.Follow(moved * sensitivity, maxSpeed, deltaTime, _stats.DragReverseSlack);
            _pad.Drag(current, _stats.PadRadius, _stats.PadDeadZone);
            return _pad.Direction;
        }

        void Release()
        {
            _touching = false;
            _follower.Reset();
            _pad.Release();
        }

        static Vector2 ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return Vector2.zero;
            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }
    }
}
