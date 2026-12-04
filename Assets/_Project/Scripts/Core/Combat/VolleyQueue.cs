using System.Collections.Generic;

namespace PictoArcher.Core
{
    /// <summary>マルチショットの「あとで撃つ弾」を待たせておき、時間が来たものを取り出す。</summary>
    public sealed class VolleyQueue
    {
        readonly List<ShotSpec> _pending = new List<ShotSpec>();

        public int Count => _pending.Count;

        public void Add(ShotSpec spec) => _pending.Add(spec);

        /// <summary>deltaTime だけ待ちを進め、時間が来た弾で due を置き換える（古く入れた順）。</summary>
        public void Tick(float deltaTime, List<ShotSpec> due)
        {
            due.Clear();
            for (int i = 0; i < _pending.Count; i++)
            {
                var spec = _pending[i];
                spec.Delay -= deltaTime;
                _pending[i] = spec;
            }
            int write = 0;
            for (int read = 0; read < _pending.Count; read++)
            {
                if (_pending[read].Delay <= 0f) due.Add(_pending[read]);
                else _pending[write++] = _pending[read];
            }
            _pending.RemoveRange(write, _pending.Count - write);
        }

        public void Clear() => _pending.Clear();
    }
}
