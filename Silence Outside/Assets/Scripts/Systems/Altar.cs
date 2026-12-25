using UnityEngine;

namespace Silence
{
    /// <summary>额头祭坛：拼词入口。</summary>
    public class AltarPuzzle : Interactable
    {
        public string Word = "WATCH";
        /// <summary>谜语：不直接说单词，只暗示它的意思。</summary>
        public string Riddle = "";
        public bool Solved;
        public int Index;
        Transform _glyphRoot;
        Light _beamLight;
        Renderer _beam;
        float _glow;

        public override string Prompt { get { return Solved ? "祭坛仍在低鸣" : "在祭坛上拼出词语"; } }
        public override bool Available { get { return !Solved; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 0.9f; } }

        public static AltarPuzzle Build(Transform parent, Vector3 localPos, float yaw, string word, int index)
        {
            GameObject root = new GameObject("Altar_" + word);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // 台体
            Prim.Box(root.transform, new Vector3(0f, 0.20f, 0f), new Vector3(3.4f, 0.40f, 2.2f), Pal.StoneGiantDark, "Base");
            Prim.Box(root.transform, new Vector3(0f, 0.52f, 0f), new Vector3(3.0f, 0.26f, 1.9f), Pal.StoneGiant, "Top");
            Prim.Box(root.transform, new Vector3(0f, 0.66f, 0f), new Vector3(2.6f, 0.04f, 1.55f), Pal.StoneLight, "Inlay");

            // 侧柱
            Prim.Box(root.transform, new Vector3(-1.44f, 0.85f, 0f), new Vector3(0.22f, 1.5f, 0.34f), Pal.StoneGiant);
            Prim.Box(root.transform, new Vector3(1.44f, 0.85f, 0f), new Vector3(0.22f, 1.5f, 0.34f), Pal.StoneGiant);

            // 凹槽（空字形）
            GameObject slots = new GameObject("Slots");
            slots.transform.SetParent(root.transform, false);
            slots.transform.localPosition = new Vector3(0f, 0.69f, 0f);
            slots.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            for (int i = 0; i < word.Length; i++)
            {
                float x = (i - (word.Length - 1) * 0.5f) * 0.46f;
                Prim.Box(slots.transform, new Vector3(x, 0f, 0f), new Vector3(0.34f, 0.02f, 0.44f), Pal.StoneGiantDark, "Slot" + i);
            }

            // 光柱（解谜后亮起）
            GameObject beam = Prim.Glow(root.transform, new Vector3(0f, 6.5f, 0f), new Vector2(2.2f, 12f), Quaternion.Euler(90f, 0f, 0f), Pal.GlowCyan);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Renderer br = beam.GetComponent<Renderer>();
            br.enabled = false;

            GameObject lightGO = new GameObject("BeamLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.6f, 0.92f, 1f);
            l.range = 16f;
            l.intensity = 0.4f;
            l.shadows = LightShadows.None;

            AltarPuzzle a = root.AddComponent<AltarPuzzle>();
            a.Word = word;
            a.Index = index;
            a._beam = br;
            a._beamLight = l;
            a._glyphRoot = slots.transform;
            return a;
        }

        public override void Use()
        {
            if (Solved) return;
            if (GameState.Letters.Count < Word.Length)
            {
                if (HUD.I != null)
                    HUD.I.Toast("祭坛沉默着。石板还差 " + (Word.Length - GameState.Letters.Count) + " 块。", 4f);
                return;
            }
            if (AudioDirector.I != null) AudioDirector.I.Click();
            if (PuzzleUI.I != null) PuzzleUI.I.Open(this);
        }

        public void Solve()
        {
            if (Solved) return;
            Solved = true;

            // 亮起整词
            GameObject g = new GameObject("SolvedWord");
            g.transform.SetParent(_glyphRoot, false);
            for (int i = 0; i < Word.Length; i++)
            {
                float x = (i - (Word.Length - 1) * 0.5f) * 0.46f;
                GameObject gg = Glyphs.Make(g.transform, Word[i], new Vector3(x, 0f, -0.03f), 0.36f, Pal.GlyphLit, 0.03f, 0.026f);
                gg.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Prim.NoShadows(gg);
            }

            if (_beam != null) _beam.enabled = true;
            if (_beamLight != null) _beamLight.intensity = 4.5f;
            _glow = 1f;

            if (AudioDirector.I != null)
            {
                AudioDirector.I.Chime();
                AudioDirector.I.Rumble(1f);
            }
            if (PlayerCamera.I != null) PlayerCamera.I.Shake(0.4f, 1.4f);
        }

        void Update()
        {
            if (!Solved) return;
            _glow = Mathf.MoveTowards(_glow, 1f, Time.deltaTime);
            if (_beamLight != null)
                _beamLight.intensity = Mathf.Lerp(_beamLight.intensity, 2.2f + Mathf.Sin(Time.time * 1.6f) * 0.5f, Time.deltaTime * 2f);
        }
    }
}
