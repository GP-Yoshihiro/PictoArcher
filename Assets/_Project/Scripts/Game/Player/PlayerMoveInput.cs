using System;
using PictoArcher.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PictoArcher.Game
{
    /// <summary>
    /// キーボード（WASD と矢印）と、マウス・タッチのドラッグを読む。キーボードを優先する。
    /// ドラッグは「前のフレームから指が動いた分だけ自キャラも動く」。押した最初のフレームは動かない（瞬間移動しない）。
    /// 入力は PlayerSystem の Tick の中で読む（action.performed は使わない）。
    /// </summary>
    public sealed class PlayerMoveInput : IMoveInput
    {
        readonly BoardScale _scale;
        bool _dragging;
        Vector2 _lastPointer;

        /// <summary>scale は画面の 1 ピクセルが盤面の何ユニットか（GameContext.BoardScale）。</summary>
        public PlayerMoveInput(BoardScale scale) => _scale = scale ?? throw new ArgumentNullException(nameof(scale));

        public Vector2 ReadMove(float sensitivity, float maxSpeed, float deltaTime)
        {
            var pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            Vector2 finger = Vector2.zero;
            if (pressed)
            {
                Vector2 current = pointer.position.ReadValue();
                // カード選択や一時停止の間は読まれないので、_dragging だけでは押し直しに気づけない。押したフレームかどうかも見る
                if (_dragging && !pointer.press.wasPressedThisFrame)
                    finger = MoveVectorResolver.FollowFinger(current - _lastPointer, _scale.WorldUnitsPerPixel, sensitivity, maxSpeed, deltaTime);
                _lastPointer = current;
            }
            _dragging = pressed;
            return MoveVectorResolver.Resolve(ReadKeyboard(), finger);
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
