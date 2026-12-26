using UnityEngine;

namespace LetterHunt
{
    /// <summary>Üçüncü şahıs kamera. Ağaç, duvar veya kaya araya girince öne kayar.</summary>
    public class CameraRig
    {
        public float Yaw, Pitch = 16f;
        float distance = 5f, shake, shoulder = 0.35f;
        /// <summary>Kameranın karaktere uzaklığı; çok yakınsa karakter gizlenir ki ekranı kaplamasın.</summary>
        public float Distance { get { return distance; } }
        public float Max = 5.4f;
        public float Shoulder = 0.35f;
        public void Shake(float power) { if (!Save.Data.noShake) shake = Mathf.Max(shake, power); }
        readonly Transform cam;
        public CameraRig(Transform cam) { this.cam = cam; }

        public void Look(Vector2 delta)
        {
            Yaw += delta.x;
            Pitch = Mathf.Clamp(Pitch - delta.y, -18f, 62f);
        }

        /// <summary>Kameraya göre verilen yönü dünya yönüne çevirir.</summary>
        public Vector2 ToWorld(Vector2 move)
        {
            float r = Yaw * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r);
            return new Vector2(move.x * c + move.y * s, -move.x * s + move.y * c);
        }

        public void Follow(Vector3 target, float height, ForestLayout map, float dt)
        {
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            shoulder = Mathf.Lerp(shoulder, Shoulder, 1f - Mathf.Exp(-8f * dt));
            var focus = target + Vector3.up * height;
            if (!Hit(map, focus + rot * new Vector3(shoulder * 1.6f, 0f, 0f))) focus += rot * new Vector3(shoulder, 0f, 0f); // omuz payı duvara girmesin
            var back = rot * Vector3.back;
            float want = Max;
            for (float d = 0.6f; d <= Max; d += 0.15f)
            {
                var p = focus + back * d;
                if (p.y < 0.3f || Hit(map, p)) { want = Mathf.Max(0.8f, d - 0.3f); break; }
            }
            distance = want < distance ? Mathf.Lerp(distance, want, 1f - Mathf.Exp(-22f * dt)) : Mathf.Lerp(distance, want, 1f - Mathf.Exp(-4f * dt));
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.4f);
            cam.position = focus + back * distance + rot * new Vector3(Mathf.PerlinNoise(Time.time * 28f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 28f) - 0.5f, 0f) * shake;
            cam.rotation = rot;
        }

        static bool Hit(ForestLayout map, Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            if (map != null && map.Kind == MapKind.Factory && (Mathf.Abs(p.x) > ForestLayout.Half - 0.3f || Mathf.Abs(p.z) > ForestLayout.Half - 0.3f)) return true; // fabrikanın dış duvarı
            if (map == null || Mathf.Abs(p.x) > ForestLayout.Half || Mathf.Abs(p.z) > ForestLayout.Half) return false;
            foreach (var o in map.Near(q))
            {
                if (o.Kind == Prop.Tree && p.y > 3.2f) { if (p.y < 8.5f && o.Distance(q) < 1.6f - o.Radius) return true; }
                else if (p.y < o.Height && o.Distance(q) < 0.2f) return true;
            }
            return false;
        }
    }
}
