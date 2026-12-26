using UnityEngine;

namespace LetterHunt
{
    /// <summary>Bir karakterin ekrandaki hali: modeli kurar, koşma/yakalama animasyonunu kodla oynatır.</summary>
    public class CharacterView : MonoBehaviour
    {
        public Agent Agent { get; private set; }
        Transform figure, body, legL, legR, armL, armR, net;
        Renderer[] renderers;
        Material[][] normal, ghost;
        float phase, swing, squash, caughtTime;
        bool wasCaught;
        Vector3 catchSpot;
        bool ghosted;
        Palette palette;

        /// <summary>Çılgın modda dev ya da minik karakter.</summary>
        public float Scale = 1f;
        /// <summary>Kamera dibine girince yalnızca gölge kalır.</summary>
        public bool TooClose;
        /// <summary>Kuşbakışı gezerken harflerin yeri belli olmasın.</summary>
        public bool Conceal;
        bool shadowOnly;
        GameObject bubble;

        public static CharacterView Create(Agent a, Transform parent, Palette pal, int hat = 0, int outfit = 0)
        {
            var go = new GameObject((a.Role == Role.Letter ? "Harf_" + a.Letter : "Avci_") + a.Id);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CharacterView>();
            v.Build(a, pal, hat, outfit);
            return v;
        }

        void Build(Agent a, Palette pal, int hat, int outfit)
        {
            int suit = outfit > 0 ? outfit + 1 : a.Id & 1;
            Agent = a; palette = pal;
            bool letter = a.Role == Role.Letter;
            figure = new GameObject("Figur").transform; // harf düz okunsun diye bütün figür yansıtılabilir
            figure.SetParent(transform, false);
            body = (letter ? ModelFactory.LetterBody(a.Letter, hat) : ModelFactory.HunterBody(suit)).ToObject("Govde", figure, pal).transform;
            float leg = letter ? 0.46f : 0.55f, arm = letter ? 0.42f : 0.4f, r = letter ? 0.062f : 0.095f;
            Paint limb = letter ? ModelFactory.LimbPaint(a.Letter) : ModelFactory.HunterSleeve(suit), shoe = letter ? ModelFactory.ShoePaint(a.Letter) : ModelFactory.HunterBoot;
            Paint hand = letter ? ModelFactory.GlovePaint : ModelFactory.HunterBoot;
            float ay = letter ? 1.08f : 1.08f, al = -0.36f, ar = 0.36f, ll = -0.17f, lr = 0.17f;
            if (letter)
            {
                al = ModelFactory.Edge(a.Letter, 0.25f, 0.3f, -1) - 0.17f; ar = ModelFactory.Edge(a.Letter, 0.25f, 0.3f, 1) + 0.17f;
                ll = ModelFactory.Edge(a.Letter, 0f, 0.09f, -1); lr = ModelFactory.Edge(a.Letter, 0f, 0.09f, 1);
                if (lr - ll < 0.24f) { float m = (ll + lr) / 2f; ll = m - 0.12f; lr = m + 0.12f; }
            }
            legL = Part(ModelFactory.Leg(limb, shoe, leg, r), "BacakL", new Vector3(ll, leg, 0), pal);
            legR = Part(ModelFactory.Leg(limb, shoe, leg, r), "BacakR", new Vector3(lr, leg, 0), pal);
            armL = Part(ModelFactory.Arm(limb, hand, arm, r * 0.85f, -1f), "KolL", new Vector3(al, ay, 0), pal);
            armR = Part(ModelFactory.Arm(limb, hand, arm, r * 0.85f, 1f), "KolR", new Vector3(ar, ay, 0), pal);
            if (!letter) net = Part(ModelFactory.Net(), "Kepce", new Vector3(0.5f, 0.68f, 0.16f), pal);

            renderers = GetComponentsInChildren<Renderer>();
            normal = new Material[renderers.Length][];
            ghost = new Material[renderers.Length][];
            var g = pal.Get(ModelFactory.GhostColor);
            for (int i = 0; i < renderers.Length; i++)
            {
                normal[i] = renderers[i].sharedMaterials;
                ghost[i] = new Material[normal[i].Length];
                for (int j = 0; j < ghost[i].Length; j++) ghost[i][j] = g;
            }
            transform.position = new Vector3(a.Pos.x, a.Y, a.Pos.y);
        }

        Transform Part(MeshKit k, string n, Vector3 pos, Palette pal)
        {
            var t = k.ToObject(n, figure, pal).transform;
            t.localPosition = pos;
            return t;
        }

        public void PlayCatch() { swing = 1f; }

        public void Refresh(float dt, bool friendly, Vector3 camPos)
        {
            float speed = Agent.Vel.magnitude;
            // Yakalanma: olduğu yerde dönerek küçülür, sonra kafeste büyüyerek belirir
            if (Agent.Caught && !wasCaught) { caughtTime = 0f; catchSpot = transform.position; }
            wasCaught = Agent.Caught;
            float pop = 1f, spin = 0f;
            var pos = new Vector3(Agent.Pos.x, Agent.Y + (Agent.Caught ? 0.25f : 0f), Agent.Pos.y);
            if (Agent.Caught && caughtTime < 1.2f)
            {
                caughtTime += dt;
                if (caughtTime < 0.7f) { float q = caughtTime / 0.7f; pos = catchSpot + Vector3.up * q * 1.1f; pop = Mathf.Max(0.02f, 1f - q * q); spin = q * q * 1080f; }
                else { float q = (caughtTime - 0.7f) / 0.5f; pop = Mathf.Max(0.02f, q * (1f + 0.6f * Mathf.Sin(q * Mathf.PI))); }
            }
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, Agent.Yaw + spin, 0f);

            phase += speed * dt * 2.6f;
            float amp = Mathf.Clamp01(speed / 4f) * 48f, s = Mathf.Sin(phase) * amp;
            if (!Agent.Grounded) s = 38f;
            legL.localRotation = Quaternion.Euler(s, 0, 0);
            legR.localRotation = Quaternion.Euler(-s, 0, 0);

            bool dance = Agent.EmoteLeft > 0f && Agent.Emote <= 3 && speed < 0.5f && !Agent.Caught;
            float beat = Time.time * 10f;
            float lift = dance ? 0f : Agent.Working ? -75f + Mathf.Sin(Time.time * 16f) * 25f : Agent.Caught ? -165f + Mathf.Sin(Time.time * 9f + Agent.Id) * 18f : Agent.Hidden ? -138f : 0f; // gizlenirken yüzünü kapatır
            armL.localRotation = Quaternion.Euler(lift != 0f ? lift : -s, 0, -10f);
            armR.localRotation = Quaternion.Euler(lift != 0f ? lift : s, 0, 10f);

            if (dance)
            {
                if (Agent.Emote == 1) // dans
                {
                    armL.localRotation = Quaternion.Euler(-120f + Mathf.Sin(beat) * 50f, 0, -20f); armR.localRotation = Quaternion.Euler(-120f - Mathf.Sin(beat) * 50f, 0, 20f);
                    legL.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(beat)) * -45f, 0, 0); legR.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Sin(beat)) * -45f, 0, 0);
                    transform.rotation *= Quaternion.Euler(0, Mathf.Sin(beat * 0.5f) * 35f, 0);
                }
                else if (Agent.Emote == 2) armR.localRotation = Quaternion.Euler(-165f, 0, Mathf.Sin(beat * 1.2f) * 35f); // el salla
                else transform.rotation *= Quaternion.Euler(0, 180f, Mathf.Sin(beat * 1.6f) * 12f);                        // alay: dönüp kıvırt
            }
            float crouch = Agent.Sneaking && !Agent.Hidden ? 0.8f : Agent.Hidden ? 0.72f + Mathf.Sin(Time.time * 7f) * 0.015f : 1f;
            squash = Mathf.Lerp(squash, crouch, 1f - Mathf.Exp(-10f * dt));
            transform.localScale = new Vector3(pop, squash * pop, pop) * Scale;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * Mathf.Clamp01(speed / 5f) * 0.09f;
            body.localPosition = new Vector3(0, bob, 0);
            if (dance && Agent.Emote == 1) body.localPosition += Vector3.up * Mathf.Abs(Mathf.Sin(beat)) * 0.12f;
            body.localRotation = Quaternion.Euler(Agent.Sprinting ? 10f : 0f, 0f, Agent.Rooted > 0f ? Mathf.Sin(Time.time * 40f) * 7f : Mathf.Sin(phase) * Mathf.Clamp01(speed / 5f) * 4f);

            if (Agent.Role == Role.Letter)
            {
                // Harf hangi taraftan bakılırsa bakılsın düz okunsun
                float side = Vector3.Dot(camPos - transform.position, transform.forward);
                figure.localScale = new Vector3(side > 0f ? -1f : 1f, 1f, 1f);
            }
            else
            {
                swing = Mathf.MoveTowards(swing, 0f, dt * 3f);
                float k = Mathf.Sin(swing * Mathf.PI);
                net.localRotation = Quaternion.Euler(-35f + k * 80f, -k * 30f, 0f);
            }

            bool inv = Agent.Invisible;
            bool show = (!inv || friendly) && !Agent.Escaped && !Conceal;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i].enabled != show) renderers[i].enabled = show;
            if (shadowOnly != TooClose)
            {
                shadowOnly = TooClose;
                for (int i = 0; i < renderers.Length; i++) renderers[i].shadowCastingMode = shadowOnly ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            // Kalkan: karakterin çevresinde dönen boncuklar
            bool shield = Agent.Shield > 0f && show && !TooClose;
            if (shield && bubble == null) { bubble = ModelFactory.ShieldModel().ToObject("Kalkan", transform, palette); }
            if (bubble != null)
            {
                if (bubble.activeSelf != shield) bubble.SetActive(shield);
                bubble.transform.localRotation = Quaternion.Euler(0f, Time.time * 220f, 0f);
            }
            if (ghosted != inv)
            {
                ghosted = inv;
                for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterials = inv ? ghost[i] : normal[i];
            }
        }
    }
}
