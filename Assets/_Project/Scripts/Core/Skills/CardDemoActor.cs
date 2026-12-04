using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 実演のある瞬間の役者1つ。位置と大きさは舞台の座標（中心が原点、横 ±CardDemo.HalfWidth、縦 ±CardDemo.HalfHeight）。
    /// </summary>
    public readonly struct CardDemoActor
    {
        public CardDemoActor(CardDemoRole role, Vector2 position, Vector2 size, float angle, float alpha, CardDemoTint tint)
        {
            Role = role;
            Position = position;
            Size = size;
            Angle = angle;
            Alpha = alpha;
            Tint = tint;
        }

        public CardDemoRole Role { get; }
        public Vector2 Position { get; }
        /// <summary>幅と高さ（舞台の単位）。</summary>
        public Vector2 Size { get; }
        /// <summary>絵を回す角度（度、反時計回り）。弾は 0 で上向き、稲妻は 0 で右向き。</summary>
        public float Angle { get; }
        /// <summary>0 より大きく 1 以下。見えない役者は一覧に入れない。</summary>
        public float Alpha { get; }
        public CardDemoTint Tint { get; }
    }
}
