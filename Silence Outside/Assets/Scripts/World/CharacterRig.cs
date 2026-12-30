using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Silence
{
    /// <summary>
    /// Microsoft Rocketbox（MIT 许可）免费写实角色与动作的运行时驱动：
    /// 从 Resources 载入角色模型和动作片段，自动摆正朝向、缩放到游戏身高、换上正确贴图材质，
    /// 并用 Legacy Animation 在 待机 / 行走 / 奔跑 / 蹲伏 / 说话 之间平滑切换。
    /// 角色原有的提灯、交互与关卡逻辑保持不变。
    /// </summary>
    public class RocketboxRig : MonoBehaviour
    {
        public Transform HeadBone { get; private set; }
        public bool Talking;
        public bool AutoIdle;
        /// <summary>贴地补偿：把脚底再向下压一点，抵消 CharacterController 胶囊体离地的微小间隙。</summary>
        public float GroundBias = 0f;
        public bool Ready { get; private set; }

        const string IdleKey = "idle";
        const string WalkKey = "walk";
        const string RunKey = "run";
        const string CrouchKey = "crouch";
        const string TalkKey = "talk";
        const string JumpKey = "jump";
        const string FallKey = "fall";
        const string CrouchWalkKey = "crouchwalk";
        const string DriveKey = "drive";
        const string DrownKey = "drown";

        Transform _fit;
        Transform _model;
        Transform _rootBone;
        Transform _pelvisBone;
        Vector3 _rootRestRigPos;
        Vector3 _standRootPos, _standPelvisPos;
        Vector3 _modelRestPos;
        Quaternion _rootRestRot, _modelRestRot;
        float _baseScale = 1f;
        float _fitYaw;
        float _yawFix, _yawFixTarget;
        readonly Dictionary<string, float> _clipYawFix = new Dictionary<string, float>();
        Transform _lThigh, _rThigh, _lArm, _rArm;
        Vector3 _restHipLat, _restShoulderLat;
        Material _bodyMat, _silverBodyMat;
        Animation _anim;
        string _state = "";

        public static RocketboxRig Attach(Transform parent, string modelPath, string modelFolder, string texPrefix, string animPrefix, float targetHeight, bool withAirClips = false, bool groundAlign = true)
        {
            GameObject go = new GameObject("Character");
            go.transform.SetParent(parent, false);
            RocketboxRig rig = go.AddComponent<RocketboxRig>();
            rig.Build(modelPath, modelFolder, texPrefix, animPrefix, targetHeight, withAirClips, groundAlign);
            return rig;
        }

        public void Build(string modelPath, string modelFolder, string texPrefix, string animPrefix, float targetHeight, bool withAirClips = false, bool groundAlign = true)
        {
            GameObject prefab = Resources.Load<GameObject>(modelPath);
            if (prefab == null)
            {
                Debug.LogWarning("[RocketboxRig] 找不到角色模型：" + modelPath);
                return;
            }

            _fit = new GameObject("Fit").transform;
            _fit.SetParent(transform, false);

            GameObject instance = Instantiate(prefab, _fit, false);
            instance.name = "Model";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            _model = instance.transform;

            StripForeignAnimation(instance);
            KeepOnlyHighPoly(instance);
            ApplyMaterials(modelFolder, texPrefix);

            // 用脚趾相对脚跟的朝向判断模型正面，把正面摆到 +Z
            float faceYaw = ComputeFaceYaw();
            _fitYaw = faceYaw;

            // 按绑定姿态的包围盒把角色缩放到目标身高，并让脚底落在 Root 原点
            Bounds b;
            if (TryComputeBounds(instance, out b) && b.size.y > 0.05f)
            {
                _baseScale = targetHeight / b.size.y;
                _fit.localRotation = Quaternion.Euler(0f, faceYaw, 0f);
                _fit.localScale = Vector3.one * _baseScale;
                instance.transform.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z);
            }
            else
            {
                _fit.localRotation = Quaternion.Euler(0f, faceYaw, 0f);
            }
            _modelRestPos = instance.transform.localPosition;
            _modelRestRot = instance.transform.localRotation;

            HeadBone = FindDeep(instance.transform, "Bip01 Head");
            _rootBone = FindDeep(instance.transform, "Bip01");
            _pelvisBone = FindDeep(instance.transform, "Bip01 Pelvis");
            if (_rootBone != null)
            {
                _rootRestRigPos = transform.InverseTransformPoint(_rootBone.position);
                _rootRestRot = _rootBone.localRotation;
            }

            SetupAnimation(instance, animPrefix, withAirClips, groundAlign);
        }

        // ---------------- 外观 / 材质 ----------------

        static void StripForeignAnimation(GameObject instance)
        {
            foreach (Animator a in instance.GetComponentsInChildren<Animator>(true)) DestroyImmediate(a);
            foreach (Animation a in instance.GetComponentsInChildren<Animation>(true)) DestroyImmediate(a);
        }

        static void KeepOnlyHighPoly(GameObject instance)
        {
            Transform[] trs = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                string n = trs[i].name.ToLowerInvariant();
                if (n.Contains("poly") && !n.Contains("hipoly") && trs[i] != instance.transform)
                    trs[i].gameObject.SetActive(false);
            }
        }

        void ApplyMaterials(string modelFolder, string texPrefix)
        {
            string path = "Characters/" + modelFolder + "/Textures/" + texPrefix;
            Texture2D bodyCol = Resources.Load<Texture2D>(path + "_body_color");
            Texture2D headCol = Resources.Load<Texture2D>(path + "_head_color");
            if (bodyCol == null || headCol == null)
            {
                // 贴图没找到时保留 FBX 自带材质，至少不会丢模型
                Debug.LogWarning("[RocketboxRig] 角色贴图缺失：" + path);
                return;
            }
            Texture2D bodyNrm = Resources.Load<Texture2D>(path + "_body_normal");
            Texture2D headNrm = Resources.Load<Texture2D>(path + "_head_normal");
            Texture2D opacity = Resources.Load<Texture2D>(path + "_opacity_color");
            Texture2D bodyMetal = Resources.Load<Texture2D>(path + "_body_metal");
            Texture2D bodySilverCol = Resources.Load<Texture2D>(path + "_body_color_silver");

            // 平时：双手都是肉色；卡琳说过那句话之后才切换到银色右手的材质
            Material body = MakeLit(bodyCol, bodyNrm, 0.20f);
            _bodyMat = body;
            _silverBodyMat = null;
            if (bodySilverCol != null)
            {
                Material silver = MakeLit(bodySilverCol, bodyNrm, 0.20f);
                if (bodyMetal != null)
                {
                    // 金属度贴图：只有右手的掌/指区域为银色金属，其余布料保持哑光
                    silver.SetTexture("_MetallicGlossMap", bodyMetal);
                    silver.EnableKeyword("_METALLICGLOSSMAP");
                    if (silver.HasProperty("_Metallic")) silver.SetFloat("_Metallic", 1f);
                    if (silver.HasProperty("_Glossiness")) silver.SetFloat("_Glossiness", 1f);
                }
                _silverBodyMat = silver;
            }
            Material head = MakeLit(headCol, headNrm, 0.26f);
            Material hair = opacity != null ? MakeFade(opacity) : head;

            Renderer[] rs = _model.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rs.Length; r++)
            {
                Renderer rend = rs[r];
                if (rend == null || !rend.gameObject.activeInHierarchy) continue;
                Material[] src = rend.sharedMaterials;
                Material[] dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    Material m = src[i];
                    string matName = m != null ? m.name.ToLowerInvariant() : "";
                    string texName = (m != null && m.mainTexture != null) ? m.mainTexture.name.ToLowerInvariant() : "";
                    string sig = texName + " " + matName;
                    if (sig.Contains("opacity")) dst[i] = hair;
                    else if (sig.Contains("head")) dst[i] = head;
                    else dst[i] = body;
                }
                rend.sharedMaterials = dst;
                rend.shadowCastingMode = ShadowCastingMode.On;
                rend.receiveShadows = true;
            }
        }

        /// <summary>切换右手是否为银色（默认肉色，剧情触发后才变银）。</summary>
        public void SetSilverHand(bool on)
        {
            if (_model == null || _bodyMat == null || _silverBodyMat == null) return;
            Material want = on ? _silverBodyMat : _bodyMat;
            Material other = on ? _bodyMat : _silverBodyMat;
            Renderer[] rs = _model.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rs.Length; r++)
            {
                Renderer rend = rs[r];
                if (rend == null || !rend.gameObject.activeInHierarchy) continue;
                Material[] mats = rend.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == other) { mats[i] = want; changed = true; }
                }
                if (changed) rend.sharedMaterials = mats;
            }
        }

        static Material MakeLit(Texture2D color, Texture2D normal, float gloss)
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            Material m = new Material(sh);
            m.color = Color.white;
            if (color != null) m.mainTexture = color;
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.9f);
            }
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        static Material MakeFade(Texture2D tex)
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Transparent/Diffuse");
            Material m = new Material(sh);
            m.color = Color.white;
            m.mainTexture = tex;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            return m;
        }

        // ---------------- 朝向 / 身高 ----------------

        float ComputeFaceYaw()
        {
            Vector3 dir = Vector3.zero;
            Transform toe = FindDeep(_model, "Bip01 L Toe0");
            Transform foot = FindDeep(_model, "Bip01 L Foot");
            if (toe != null && foot != null)
            {
                Vector3 a = _model.InverseTransformPoint(foot.position);
                Vector3 c = _model.InverseTransformPoint(toe.position);
                dir = c - a;
            }
            if (dir.x * dir.x + dir.z * dir.z < 0.000001f)
            {
                Transform skull = FindDeep(_model, "Bip01 Head");
                Transform le = FindDeep(_model, "Bip01 LEye");
                Transform re = FindDeep(_model, "Bip01 REye");
                if (skull != null && le != null && re != null)
                {
                    Vector3 a = _model.InverseTransformPoint(skull.position);
                    Vector3 c = _model.InverseTransformPoint((le.position + re.position) * 0.5f);
                    dir = c - a;
                }
            }
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.000001f) return 0f;
            return -Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }

        static bool TryComputeBounds(GameObject root, out Bounds bounds)
        {
            bounds = new Bounds();
            bool has = false;
            Transform rt = root.transform;
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                Bounds lb;
                if (r is SkinnedMeshRenderer)
                {
                    SkinnedMeshRenderer smr = (SkinnedMeshRenderer)r;
                    if (smr.sharedMesh == null) continue;
                    lb = smr.sharedMesh.bounds;
                }
                else
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    lb = mf.sharedMesh.bounds;
                }
                Vector3 c = lb.center, e = lb.extents;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = c + new Vector3((k & 1) == 0 ? -e.x : e.x, (k & 2) == 0 ? -e.y : e.y, (k & 4) == 0 ? -e.z : e.z);
                    Vector3 p = rt.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (!has) { bounds = new Bounds(p, Vector3.zero); has = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return has;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            Transform[] trs = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
                if (trs[i].name == name) return trs[i];
            return null;
        }

        // ---------------- 动作 ----------------

        void SetupAnimation(GameObject instance, string animPrefix, bool withAirClips, bool groundAlign)
        {
            _anim = instance.AddComponent<Animation>();
            _anim.playAutomatically = false;
            _anim.cullingType = AnimationCullingType.AlwaysAnimate;

            bool any = false;
            any |= AddClip(animPrefix + "_idle_neutral_01", IdleKey);
            any |= AddClip(animPrefix + "_walk_neutral", WalkKey);
            string runFile = animPrefix == "m" ? animPrefix + "_run_fast_01" : animPrefix + "_run_neutral";
            any |= AddClip(runFile, RunKey);
            any |= AddClip(animPrefix + "_crouch_idle", CrouchKey);
            any |= AddClip(animPrefix + "_gestic_talk_neutral_01", TalkKey);
            if (!any)
            {
                Debug.LogWarning("[RocketboxRig] 没有载入到任何动作片段：" + animPrefix);
                return;
            }
            Ready = true;
            // 记录绑定姿态下骨盆/肩部的横向朝向，用来量出每个动作是否把身体带偏了
            _lThigh = FindDeep(instance.transform, "Bip01 L Thigh");
            _rThigh = FindDeep(instance.transform, "Bip01 R Thigh");
            _lArm = FindDeep(instance.transform, "Bip01 L UpperArm");
            _rArm = FindDeep(instance.transform, "Bip01 R UpperArm");
            _restHipLat = LateralDir(_lThigh, _rThigh);
            _restShoulderLat = LateralDir(_lArm, _rArm);
            if (_anim.GetClip(IdleKey) != null)
            {
                // 先采样待机动作得到自然站姿，再在它的基础上烘焙詹姆斯的跳跃 / 坠落动画，
                // 以及基于蹲伏姿态的蹲行循环动画（不再把身体压扁）
                if (withAirClips)
                {
                    _anim.GetClip(IdleKey).SampleAnimation(instance, 0.4f);
                    BuildAirClips(instance);
                    AnimationClip crouch = _anim.GetClip(CrouchKey);
                    if (crouch != null)
                    {
                        crouch.SampleAnimation(instance, 0.4f);
                        BuildCrouchWalkClip(instance);
                    }
                }
                _dynamicGround = groundAlign;
                _groundAlign = groundAlign;
                _feetRenderers = instance.GetComponentsInChildren<Renderer>(true);
                if (groundAlign)
                {
                    // 分别采样各个动作的真实脚底高度，逐状态把角色贴紧地面（不浮空也不陷入）
                    _anim.GetClip(IdleKey).SampleAnimation(instance, 0.4f);
                    ComputeGroundOffsets(instance);
                    _anim.GetClip(IdleKey).SampleAnimation(instance, 0.4f);
                }
                ComputeClipYawFixes(instance);
                _anim.Play(IdleKey);
                _state = IdleKey;
                _yawFix = _yawFixTarget = YawFixFor(IdleKey);
            }
        }

        // ---------------- 朝向修正：动作把身体转向一侧时自动掰回正前方 ----------------

        /// <summary>左右两根骨头在角色根空间里的横向（水平面）方向。</summary>
        Vector3 LateralDir(Transform a, Transform b)
        {
            if (a == null || b == null) return Vector3.zero;
            Vector3 v = transform.InverseTransformPoint(a.position) - transform.InverseTransformPoint(b.position);
            v.y = 0f;
            return v.sqrMagnitude > 0.000001f ? v.normalized : Vector3.zero;
        }

        /// <summary>采样当前姿态：骨盆与肩部的横向朝向相对绑定姿态偏了多少度（绕竖直轴，向右为正）。</summary>
        bool MeasureBodyYaw(out float deg)
        {
            float sin = 0f, cos = 0f;
            int n = 0;
            Vector3 hip = LateralDir(_lThigh, _rThigh);
            if (hip != Vector3.zero && _restHipLat != Vector3.zero)
            {
                float a = Vector3.SignedAngle(_restHipLat, hip, Vector3.up);
                sin += Mathf.Sin(a * Mathf.Deg2Rad); cos += Mathf.Cos(a * Mathf.Deg2Rad); n++;
            }
            Vector3 sho = LateralDir(_lArm, _rArm);
            if (sho != Vector3.zero && _restShoulderLat != Vector3.zero)
            {
                float a = Vector3.SignedAngle(_restShoulderLat, sho, Vector3.up);
                sin += Mathf.Sin(a * Mathf.Deg2Rad); cos += Mathf.Cos(a * Mathf.Deg2Rad); n++;
            }
            deg = n > 0 ? Mathf.Atan2(sin, cos) * Mathf.Rad2Deg : 0f;
            return n > 0;
        }

        /// <summary>
        /// 逐动作采样一整圈，量出身体平均朝向相对正前方的偏差（例如奔跑片段整体斜向一侧）。
        /// 只记录明显偏转（≥4°）的动作，运行时在 _fit 上反向补回，动作本身的肢体节奏不变。
        /// </summary>
        void ComputeClipYawFixes(GameObject instance)
        {
            _clipYawFix.Clear();
            string[] keys = { IdleKey, WalkKey, RunKey, CrouchKey, TalkKey };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                AnimationClip clip = _anim.GetClip(key);
                if (clip == null || clip.length <= 0.01f) continue;
                int frames = Mathf.Clamp(Mathf.CeilToInt(clip.length * 6f), 6, 16);
                float sin = 0f, cos = 0f;
                int count = 0;
                for (int f = 0; f < frames; f++)
                {
                    float t = clip.length * f / frames;
                    clip.SampleAnimation(instance, t);
                    // 与 LateUpdate 保持一致：根骨旋转锁回绑定姿态后再量实际朝向
                    if (_rootBone != null) _rootBone.localRotation = _rootRestRot;
                    float d;
                    if (!MeasureBodyYaw(out d)) continue;
                    sin += Mathf.Sin(d * Mathf.Deg2Rad);
                    cos += Mathf.Cos(d * Mathf.Deg2Rad);
                    count++;
                }
                if (count == 0) continue;
                float avg = Mathf.Atan2(sin, cos) * Mathf.Rad2Deg;
                if (Mathf.Abs(avg) >= 4f) _clipYawFix[key] = Mathf.Clamp(avg, -75f, 75f);
            }
        }

        float YawFixFor(string key)
        {
            float v;
            if (_clipYawFix.TryGetValue(key, out v)) return v;
            if (key == JumpKey || key == FallKey)
                return _clipYawFix.TryGetValue(IdleKey, out v) ? v : 0f;
            if (key == CrouchWalkKey)
                return _clipYawFix.TryGetValue(CrouchKey, out v) ? v : 0f;
            return 0f;
        }

        readonly Dictionary<string, float> _clipGroundOffsets = new Dictionary<string, float>();
        float _groundOffset, _targetGroundOffset;
        float _groundProbe;
        bool _dynamicGround;
        bool _groundAlign;
        Renderer[] _feetRenderers;
        Mesh _bakeMesh;
        readonly List<Vector3> _bakeVerts = new List<Vector3>(16384);

        /// <summary>
        /// 逐个动作采样蒙皮网格，记录每个动作的最低脚底相对根骨原点的高度差。
        /// 运行时按当前动作平滑应用偏移，让站立、行走、奔跑、蹲伏、蹲行都贴住地面且不会陷进去。
        /// </summary>
        void ComputeGroundOffsets(GameObject instance)
        {
            _clipGroundOffsets.Clear();
            string[] keys = { IdleKey, WalkKey, RunKey, CrouchKey, TalkKey, CrouchWalkKey };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                AnimationClip clip = _anim.GetClip(key);
                if (clip == null || clip.length <= 0.01f) continue;
                int frames = Mathf.Clamp(Mathf.CeilToInt(clip.length * 8f), 6, 14);
                float minRel = float.MaxValue;
                for (int f = 0; f < frames; f++)
                {
                    float t = clip.length * f / frames;
                    clip.SampleAnimation(instance, t);
                    float my = MinSkinnedY(instance);
                    if (my < 1e8f)
                    {
                        float rel = my - transform.position.y;
                        if (rel < minRel) minRel = rel;
                    }
                }
                if (minRel < 1e8f) _clipGroundOffsets[key] = -minRel;
            }
            if (!_clipGroundOffsets.ContainsKey(IdleKey)) _clipGroundOffsets[IdleKey] = 0f;
            float idle = _clipGroundOffsets[IdleKey];
            if (!_clipGroundOffsets.ContainsKey(TalkKey)) _clipGroundOffsets[TalkKey] = idle;
            _clipGroundOffsets[JumpKey] = idle;
            _clipGroundOffsets[FallKey] = idle;
            _groundOffset = _targetGroundOffset = idle;
        }

        float MinSkinnedY(GameObject instance)
        {
            if (_feetRenderers == null) _feetRenderers = instance.GetComponentsInChildren<Renderer>(true);
            if (_bakeMesh == null) { _bakeMesh = new Mesh(); _bakeMesh.MarkDynamic(); }
            float minY = float.MaxValue;
            for (int i = 0; i < _feetRenderers.Length; i++)
            {
                Renderer r = _feetRenderers[i];
                if (r == null || !r.gameObject.activeInHierarchy || !r.enabled) continue;
                SkinnedMeshRenderer smr = r as SkinnedMeshRenderer;
                if (smr != null && smr.sharedMesh != null)
                {
                    smr.BakeMesh(_bakeMesh);
                    _bakeVerts.Clear();
                    _bakeMesh.GetVertices(_bakeVerts);
                    Matrix4x4 m = smr.transform.localToWorldMatrix;
                    for (int v = 0; v < _bakeVerts.Count; v++)
                    {
                        float wy = m.MultiplyPoint3x4(_bakeVerts[v]).y;
                        if (wy < minY) minY = wy;
                    }
                }
                else if (r.bounds.size.y > 0.01f)
                {
                    if (r.bounds.min.y < minY) minY = r.bounds.min.y;
                }
            }
            return minY;
        }

        bool AddClip(string file, string key)
        {
            AnimationClip clip = LoadClip(file);
            if (clip == null) return false;
            clip.wrapMode = WrapMode.Loop;
            clip.legacy = true;
            _anim.AddClip(clip, key);
            AnimationState st = _anim[key];
            if (st != null)
            {
                st.wrapMode = WrapMode.Loop;
                st.layer = 0;
                st.blendMode = AnimationBlendMode.Blend;
            }
            return true;
        }

        static AnimationClip LoadClip(string file)
        {
            AnimationClip[] clips = Resources.LoadAll<AnimationClip>("Characters/Animations/" + file);
            AnimationClip best = PickLongest(clips);
            if (best != null) return best;
            // 兜底：有些导入方式下按文件夹加载再按文件名匹配
            clips = Resources.LoadAll<AnimationClip>("Characters/Animations");
            if (clips != null)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    AnimationClip c = clips[i];
                    if (c != null && c.name.IndexOf(file, StringComparison.OrdinalIgnoreCase) >= 0)
                        if (best == null || c.length > best.length) best = c;
                }
            }
            return best;
        }

        static AnimationClip PickLongest(AnimationClip[] clips)
        {
            if (clips == null) return null;
            AnimationClip best = null;
            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip c = clips[i];
                if (c == null || c.length < 0.05f) continue;
                if (best == null || c.length > best.length) best = c;
            }
            return best;
        }

        // ---------------- 程序化生成：跳跃 / 坠落动作 ----------------

        class PoseBone
        {
            public Transform bone;
            public string path;
            public Quaternion baseLocal;
            public Vector3 axisPitch, axisYaw, axisRoll;
            public int side;
        }

        readonly List<PoseBone> _poseBones = new List<PoseBone>();
        const float JumpLen = 0.55f;
        const float FallLen = 0.90f;

        void BuildAirClips(GameObject instance)
        {
            CapturePoseBones();
            if (_poseBones.Count == 0) return;
            _standRootPos = _rootBone != null ? _rootBone.localPosition : Vector3.zero;
            _standPelvisPos = _pelvisBone != null ? _pelvisBone.localPosition : Vector3.zero;
            string rootPath = _rootBone != null ? RelativePath(_rootBone, _model) : null;
            string pelvisPath = _pelvisBone != null ? RelativePath(_pelvisBone, _model) : null;

            AnimationClip jump = new AnimationClip();
            jump.name = "GeneratedJump";
            jump.legacy = true;
            jump.frameRate = 30f;
            BakePoseClip(jump, JumpLen, JumpPose);
            // 跳跃 / 坠落从站姿出发：把根骨与骨盆的位置曲线写回站姿高度，避免从蹲姿起跳时高度残留
            SetPositionCurves(jump, rootPath, delegate(float t) { return _standRootPos; }, JumpLen);
            SetPositionCurves(jump, pelvisPath, delegate(float t) { return _standPelvisPos; }, JumpLen);
            jump.wrapMode = WrapMode.ClampForever;
            _anim.AddClip(jump, JumpKey);
            AnimationState js = _anim[JumpKey];
            if (js != null)
            {
                js.wrapMode = WrapMode.ClampForever;
                js.layer = 0;
                js.blendMode = AnimationBlendMode.Blend;
            }

            AnimationClip fall = new AnimationClip();
            fall.name = "GeneratedFall";
            fall.legacy = true;
            fall.frameRate = 30f;
            BakePoseClip(fall, FallLen, FallPose);
            SetPositionCurves(fall, rootPath, delegate(float t) { return _standRootPos; }, FallLen);
            SetPositionCurves(fall, pelvisPath, delegate(float t) { return _standPelvisPos; }, FallLen);
            fall.wrapMode = WrapMode.Loop;
            _anim.AddClip(fall, FallKey);
            AnimationState fs = _anim[FallKey];
            if (fs != null)
            {
                fs.wrapMode = WrapMode.Loop;
                fs.layer = 0;
                fs.blendMode = AnimationBlendMode.Blend;
            }

            // 溺水俯卧漂浮：双手、双脚都自然垂向下方（朝水底），身体本身由 Root 翻转成俯卧
            AnimationClip drown = new AnimationClip();
            drown.name = "GeneratedDrown";
            drown.legacy = true;
            drown.frameRate = 30f;
            BakePoseClip(drown, 1.0f, DrownPose);
            SetPositionCurves(drown, rootPath, delegate(float t) { return _standRootPos; }, 1.0f);
            SetPositionCurves(drown, pelvisPath, delegate(float t) { return _standPelvisPos; }, 1.0f);
            drown.wrapMode = WrapMode.ClampForever;
            _anim.AddClip(drown, DrownKey);
            AnimationState ds = _anim[DrownKey];
            if (ds != null)
            {
                ds.wrapMode = WrapMode.ClampForever;
                ds.layer = 0;
                ds.blendMode = AnimationBlendMode.Blend;
            }
        }

        /// <summary>溺水漂浮的固定姿势：俯卧时四肢朝下（模型空间的 +Z 在 Root 翻转后就是世界下方）。</summary>
        static Vector3 DrownPose(PoseBone pb, float t)
        {
            switch (pb.bone.name)
            {
                case "Bip01 Spine": return new Vector3(-3f, 0f, 0f);
                case "Bip01 Spine1": return new Vector3(-2f, 0f, 0f);
                case "Bip01 Spine2": return new Vector3(-1f, 0f, 0f);
                case "Bip01 Neck": return new Vector3(4f, 0f, 0f);
                case "Bip01 Head": return new Vector3(2f, 0f, 0f);
                case "Bip01 L UpperArm":
                case "Bip01 R UpperArm":
                    return new Vector3(-84f, 0f, -pb.side * 3f);
                case "Bip01 L Forearm":
                case "Bip01 R Forearm":
                    return new Vector3(-8f, 0f, 0f);
                case "Bip01 L Hand":
                case "Bip01 R Hand":
                    return new Vector3(-4f, 0f, 0f);
                case "Bip01 L Thigh":
                case "Bip01 R Thigh":
                    return new Vector3(-86f, 0f, pb.side * 3f);
                case "Bip01 L Calf":
                case "Bip01 R Calf":
                    return new Vector3(8f, 0f, 0f);
                case "Bip01 L Foot":
                case "Bip01 R Foot":
                    return new Vector3(16f, 0f, 0f);
            }
            return Vector3.zero;
        }

        /// <summary>切入 / 退出溺水漂浮姿势。切入时关闭贴地修正，避免模型被抬离水面或缓慢下沉。</summary>
        public void SetDrownPose(bool on)
        {
            if (!Ready || _anim == null) return;
            if (on)
            {
                _dynamicGround = false;
                _groundOffset = 0f;
                _targetGroundOffset = 0f;
                _yawFix = _yawFixTarget = 0f;
                if (_anim.GetClip(DrownKey) != null)
                {
                    _anim.CrossFade(DrownKey, 0.5f, PlayMode.StopSameLayer);   // 较长的过渡，四肢缓缓垂下去
                    _state = DrownKey;
                }
            }
            else
            {
                _dynamicGround = _groundAlign;
                _state = "";
                float idle;
                _groundOffset = _clipGroundOffsets.TryGetValue(IdleKey, out idle) ? idle - GroundBias : 0f;
                _targetGroundOffset = _groundOffset;
            }
        }

        const float CrouchWalkLen = 0.95f;

        /// <summary>
        /// 以 Rocketbox 蹲伏待机姿态为基础，烘焙一套真正的蹲行循环动作：
        /// 保持蹲低的骨盆高度，双腿交替迈步、屈膝、摆臂，而不是把站立身体压扁。
        /// </summary>
        void BuildCrouchWalkClip(GameObject instance)
        {
            CapturePoseBones();
            if (_poseBones.Count == 0) return;
            Vector3 crouchRoot = _rootBone != null ? _rootBone.localPosition : Vector3.zero;
            Vector3 crouchPelvis = _pelvisBone != null ? _pelvisBone.localPosition : Vector3.zero;
            string rootPath = _rootBone != null ? RelativePath(_rootBone, _model) : null;
            string pelvisPath = _pelvisBone != null ? RelativePath(_pelvisBone, _model) : null;

            AnimationClip clip = new AnimationClip();
            clip.name = "GeneratedCrouchWalk";
            clip.legacy = true;
            clip.frameRate = 30f;
            BakePoseClip(clip, CrouchWalkLen, CrouchWalkPose);
            // 根骨：保持蹲低高度，迈步时略微下沉抵消抬脚，让脚尽量贴住地面
            SetPositionCurves(clip, rootPath, delegate(float t)
            {
                float a = (t / CrouchWalkLen) * Mathf.PI * 2f;
                float sink = 0.015f + 0.035f * Mathf.Abs(Mathf.Sin(a));
                return crouchRoot + new Vector3(0f, -sink, 0f);
            }, CrouchWalkLen);
            SetPositionCurves(clip, pelvisPath, delegate(float t)
            {
                float a = (t / CrouchWalkLen) * Mathf.PI * 2f;
                return crouchPelvis + new Vector3(0f, -0.008f * Mathf.Abs(Mathf.Sin(a)), 0f);
            }, CrouchWalkLen);
            clip.wrapMode = WrapMode.Loop;
            _anim.AddClip(clip, CrouchWalkKey);
            AnimationState st = _anim[CrouchWalkKey];
            if (st != null)
            {
                st.wrapMode = WrapMode.Loop;
                st.layer = 0;
                st.blendMode = AnimationBlendMode.Blend;
            }
        }

        static void SetPositionCurves(AnimationClip clip, string path, Func<float, Vector3> pos, float length)
        {
            if (string.IsNullOrEmpty(path)) return;
            int steps = Mathf.Max(2, Mathf.CeilToInt(length * 30f));
            AnimationCurve cx = new AnimationCurve(), cy = new AnimationCurve(), cz = new AnimationCurve();
            for (int i = 0; i <= steps; i++)
            {
                float t = length * i / steps;
                Vector3 p = pos(t);
                cx.AddKey(new Keyframe(t, p.x));
                cy.AddKey(new Keyframe(t, p.y));
                cz.AddKey(new Keyframe(t, p.z));
            }
            SmoothCurve(cx); SmoothCurve(cy); SmoothCurve(cz);
            clip.SetCurve(path, typeof(Transform), "localPosition.x", cx);
            clip.SetCurve(path, typeof(Transform), "localPosition.y", cy);
            clip.SetCurve(path, typeof(Transform), "localPosition.z", cz);
        }

        static Vector3 CrouchWalkPose(PoseBone pb, float t)
        {
            float p = Mathf.Clamp01(t / CrouchWalkLen);
            float a = p * Mathf.PI * 2f;
            float s = Mathf.Sin(a), c = Mathf.Cos(a), s2 = Mathf.Sin(a * 2f);
            switch (pb.bone.name)
            {
                case "Bip01 Pelvis":
                    return new Vector3(1.2f * s2, 4f * s, 1.2f * c);
                case "Bip01 Spine":
                    return new Vector3(1.5f + 1.2f * s2, -2f * s, 0f);
                case "Bip01 Spine1":
                    return new Vector3(0.8f * s2, 1.2f * s, 0f);
                case "Bip01 Spine2":
                    return new Vector3(0.8f * s2, 0f, 0f);
                case "Bip01 Head":
                    return new Vector3(-1.2f * s2, 1.2f * s, 0f);
                case "Bip01 L UpperArm":
                    return new Vector3(10f * s, 0f, 0f);
                case "Bip01 R UpperArm":
                    return new Vector3(-10f * s, 0f, 0f);
                case "Bip01 L Forearm":
                    return new Vector3(-4f + 4f * s, 0f, 0f);
                case "Bip01 R Forearm":
                    return new Vector3(-4f - 4f * s, 0f, 0f);
                case "Bip01 L Thigh":
                    return new Vector3(-9f * s, 0f, 0f);
                case "Bip01 R Thigh":
                    return new Vector3(9f * s, 0f, 0f);
                // 支撑腿保持原蹲姿角度，只有摆动腿稍微屈膝抬脚，避免双脚同时离地
                case "Bip01 L Calf":
                    return new Vector3(10f * Mathf.Max(0f, s), 0f, 0f);
                case "Bip01 R Calf":
                    return new Vector3(10f * Mathf.Max(0f, -s), 0f, 0f);
                case "Bip01 L Foot":
                    return new Vector3(-5f * s, 0f, 0f);
                case "Bip01 R Foot":
                    return new Vector3(5f * s, 0f, 0f);
            }
            return Vector3.zero;
        }

        void CapturePoseBones()
        {
            _poseBones.Clear();
            Quaternion rigInv = Quaternion.Inverse(transform.rotation);
            string[] names = new string[]
            {
                "Bip01 Pelvis", "Bip01 Spine", "Bip01 Spine1", "Bip01 Spine2", "Bip01 Neck", "Bip01 Head",
                "Bip01 L Clavicle", "Bip01 R Clavicle",
                "Bip01 L UpperArm", "Bip01 L Forearm", "Bip01 L Hand",
                "Bip01 R UpperArm", "Bip01 R Forearm", "Bip01 R Hand",
                "Bip01 L Thigh", "Bip01 L Calf", "Bip01 L Foot", "Bip01 L Toe0",
                "Bip01 R Thigh", "Bip01 R Calf", "Bip01 R Foot", "Bip01 R Toe0"
            };
            for (int i = 0; i < names.Length; i++)
            {
                Transform b = FindDeep(_model, names[i]);
                if (b == null || b.parent == null) continue;
                PoseBone pb = new PoseBone();
                pb.bone = b;
                pb.path = RelativePath(b, _model);
                pb.baseLocal = b.localRotation;
                Quaternion parentInRig = rigInv * b.parent.rotation;
                Quaternion invParent = Quaternion.Inverse(parentInRig);
                pb.axisPitch = invParent * Vector3.right;
                pb.axisYaw = invParent * Vector3.up;
                pb.axisRoll = invParent * Vector3.forward;
                Vector3 rigPos = transform.InverseTransformPoint(b.position);
                pb.side = rigPos.x >= 0f ? 1 : -1;
                _poseBones.Add(pb);
            }
        }

        static string RelativePath(Transform bone, Transform root)
        {
            Transform t = bone;
            string p = t.name;
            while (t.parent != null && t.parent != root)
            {
                t = t.parent;
                p = t.name + "/" + p;
            }
            return p;
        }

        static Quaternion PoseQuat(PoseBone pb, Vector3 d)
        {
            Quaternion q = Quaternion.AngleAxis(d.x, pb.axisPitch)
                         * Quaternion.AngleAxis(d.y, pb.axisYaw)
                         * Quaternion.AngleAxis(d.z, pb.axisRoll);
            return q * pb.baseLocal;
        }

        void BakePoseClip(AnimationClip clip, float length, Func<PoseBone, float, Vector3> pose)
        {
            clip.frameRate = 30f;
            int steps = Mathf.Max(4, Mathf.CeilToInt(length * 30f));
            for (int bi = 0; bi < _poseBones.Count; bi++)
            {
                PoseBone pb = _poseBones[bi];
                AnimationCurve cx = new AnimationCurve(), cy = new AnimationCurve(), cz = new AnimationCurve(), cw = new AnimationCurve();
                Quaternion prev = Quaternion.identity;
                bool hasPrev = false;
                for (int i = 0; i <= steps; i++)
                {
                    float t = length * i / steps;
                    Quaternion q = PoseQuat(pb, pose(pb, t));
                    if (hasPrev && Quaternion.Dot(prev, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    prev = q;
                    hasPrev = true;
                    cx.AddKey(new Keyframe(t, q.x));
                    cy.AddKey(new Keyframe(t, q.y));
                    cz.AddKey(new Keyframe(t, q.z));
                    cw.AddKey(new Keyframe(t, q.w));
                }
                SmoothCurve(cx); SmoothCurve(cy); SmoothCurve(cz); SmoothCurve(cw);
                clip.SetCurve(pb.path, typeof(Transform), "localRotation.x", cx);
                clip.SetCurve(pb.path, typeof(Transform), "localRotation.y", cy);
                clip.SetCurve(pb.path, typeof(Transform), "localRotation.z", cz);
                clip.SetCurve(pb.path, typeof(Transform), "localRotation.w", cw);
            }
        }

        static void SmoothCurve(AnimationCurve c)
        {
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
        }

        /// <summary>按 (时间, 数值) 分段做平滑插值。</summary>
        static float KeyStep(float p, params float[] tv)
        {
            if (tv.Length < 2) return 0f;
            if (p <= tv[0]) return tv[1];
            for (int i = 2; i < tv.Length; i += 2)
            {
                if (p <= tv[i])
                {
                    float t0 = tv[i - 2], v0 = tv[i - 1], t1 = tv[i], v1 = tv[i + 1];
                    float k = Mathf.Clamp01((p - t0) / Mathf.Max(0.0001f, t1 - t0));
                    k = k * k * (3f - 2f * k);
                    return Mathf.Lerp(v0, v1, k);
                }
            }
            return tv[tv.Length - 1];
        }

        static Vector3 JumpPose(PoseBone pb, float t)
        {
            float p = Mathf.Clamp01(t / JumpLen);
            switch (pb.bone.name)
            {
                case "Bip01 Pelvis":
                    return new Vector3(KeyStep(p, 0f, 4f, 0.35f, -3f, 1f, 2f), 0f, 0f);
                case "Bip01 Spine":
                    return new Vector3(KeyStep(p, 0f, 10f, 0.32f, 3f, 1f, 7f), 0f, 0f);
                case "Bip01 Spine1":
                    return new Vector3(KeyStep(p, 0f, 6f, 0.32f, 2f, 1f, 5f), 0f, 0f);
                case "Bip01 Spine2":
                    return new Vector3(KeyStep(p, 0f, 2f, 1f, 2f), 0f, 0f);
                case "Bip01 Neck":
                    return new Vector3(KeyStep(p, 0f, -3f, 0.35f, -7f, 1f, -2f), 0f, 0f);
                case "Bip01 Head":
                    return new Vector3(KeyStep(p, 0f, -6f, 0.35f, -10f, 1f, -2f), 0f, 0f);
                case "Bip01 L UpperArm":
                case "Bip01 R UpperArm":
                {
                    float pitch = KeyStep(p, 0f, 26f, 0.22f, -70f, 0.45f, -104f, 1f, -32f);
                    float roll = pb.side * KeyStep(p, 0f, 10f, 0.45f, 24f, 1f, 16f);
                    return new Vector3(pitch, 0f, roll);
                }
                case "Bip01 L Forearm":
                case "Bip01 R Forearm":
                    return new Vector3(KeyStep(p, 0f, -14f, 0.25f, -34f, 0.45f, -48f, 1f, -22f), 0f, 0f);
                case "Bip01 L Hand":
                case "Bip01 R Hand":
                    return new Vector3(KeyStep(p, 0f, 0f, 0.45f, -12f, 1f, 0f), 0f, 0f);
                case "Bip01 L Thigh":
                    return new Vector3(KeyStep(p, 0f, -34f, 0.22f, 8f, 0.45f, -62f, 1f, -30f), 0f, pb.side * 3f);
                case "Bip01 L Calf":
                    return new Vector3(KeyStep(p, 0f, 62f, 0.22f, 8f, 0.45f, 90f, 1f, 48f), 0f, 0f);
                case "Bip01 L Foot":
                    return new Vector3(KeyStep(p, 0f, -22f, 0.22f, 16f, 0.45f, -8f, 1f, -12f), 0f, 0f);
                case "Bip01 R Thigh":
                    return new Vector3(KeyStep(p, 0f, -34f, 0.22f, 6f, 0.45f, -16f, 1f, -12f), 0f, pb.side * 3f);
                case "Bip01 R Calf":
                    return new Vector3(KeyStep(p, 0f, 62f, 0.22f, 8f, 0.45f, 46f, 1f, 32f), 0f, 0f);
                case "Bip01 R Foot":
                    return new Vector3(KeyStep(p, 0f, -22f, 0.22f, 16f, 0.45f, 4f, 1f, -8f), 0f, 0f);
            }
            return Vector3.zero;
        }

        static Vector3 FallPose(PoseBone pb, float t)
        {
            float p = Mathf.Clamp01(t / FallLen);
            float a = p * Mathf.PI * 2f;
            float s = Mathf.Sin(a), s2 = Mathf.Sin(a * 2f);
            switch (pb.bone.name)
            {
                case "Bip01 Pelvis":
                    return new Vector3(2f + 2f * s2, 3.5f * s, 2.5f * Mathf.Sin(a + 0.8f));
                case "Bip01 Spine":
                    return new Vector3(-7f + 3f * s2, -2f * s, 0f);
                case "Bip01 Spine1":
                    return new Vector3(5f + 2f * Mathf.Sin(a + 0.5f), 0f, 2f * s);
                case "Bip01 Spine2":
                    return new Vector3(2f + 2f * Mathf.Sin(a + 1f), 0f, 0f);
                case "Bip01 Neck":
                    return new Vector3(6f, 4f * s, 0f);
                case "Bip01 Head":
                    return new Vector3(13f + 4f * Mathf.Sin(a + 0.6f), 3f * Mathf.Sin(a + 0.5f), 0f);
                case "Bip01 L UpperArm":
                    return new Vector3(-26f + 17f * Mathf.Sin(a + 0.4f), 0f, pb.side * (52f + 15f * Mathf.Sin(a * 2f + 1f)));
                case "Bip01 R UpperArm":
                    return new Vector3(-26f + 17f * Mathf.Sin(a + 2.6f), 0f, pb.side * (52f + 15f * Mathf.Sin(a * 2f + 2.3f)));
                case "Bip01 L Forearm":
                    return new Vector3(-42f + 20f * Mathf.Sin(a * 2f + 0.6f), 0f, 0f);
                case "Bip01 R Forearm":
                    return new Vector3(-42f + 20f * Mathf.Sin(a * 2f + 3.7f), 0f, 0f);
                case "Bip01 L Hand":
                    return new Vector3(6f * Mathf.Sin(a * 2f + 0.4f), 0f, 0f);
                case "Bip01 R Hand":
                    return new Vector3(6f * Mathf.Sin(a * 2f + 3.4f), 0f, 0f);
                case "Bip01 L Thigh":
                    return new Vector3(-24f + 13f * Mathf.Sin(a + 0.5f), 0f, pb.side * (7f + 2f * s));
                case "Bip01 R Thigh":
                    return new Vector3(-8f + 13f * Mathf.Sin(a + 2.4f), 0f, pb.side * (9f + 2f * s));
                case "Bip01 L Calf":
                    return new Vector3(44f + 17f * Mathf.Sin(a * 2f + 0.4f), 0f, 0f);
                case "Bip01 R Calf":
                    return new Vector3(34f + 16f * Mathf.Sin(a * 2f + 1.7f), 0f, 0f);
                case "Bip01 L Foot":
                    return new Vector3(10f + 8f * Mathf.Sin(a * 2f), 0f, 0f);
                case "Bip01 R Foot":
                    return new Vector3(8f + 8f * Mathf.Sin(a * 2f + 1.2f), 0f, 0f);
            }
            return Vector3.zero;
        }

        // ---------------- 车内坐姿：让写实角色坐在驾驶位 ----------------

        /// <summary>把角色摆成坐姿驾驶循环：臀腿前屈、小腿垂下、双臂前伸扶方向盘，并保持轻微呼吸。</summary>
        public void SetSeatedDrivingPose()
        {
            if (_anim == null || _model == null) return;
            AnimationClip idle = _anim.GetClip(IdleKey);
            if (idle != null) idle.SampleAnimation(_model.gameObject, 0.4f);
            CapturePoseBones();
            if (_poseBones.Count == 0) return;

            AnimationClip clip = new AnimationClip();
            clip.name = "SeatedDrive";
            clip.legacy = true;
            clip.frameRate = 30f;
            BakePoseClip(clip, 1.2f, DrivePose);
            clip.wrapMode = WrapMode.Loop;
            _anim.AddClip(clip, DriveKey);
            AnimationState st = _anim[DriveKey];
            if (st != null)
            {
                st.wrapMode = WrapMode.Loop;
                st.layer = 0;
                st.blendMode = AnimationBlendMode.Blend;
            }
            _anim.Play(DriveKey);
            _state = DriveKey;
        }

        static Vector3 DrivePose(PoseBone pb, float t)
        {
            float a = t / 1.2f * Mathf.PI * 2f;
            float breath = Mathf.Sin(a);
            switch (pb.bone.name)
            {
                case "Bip01 Pelvis":
                    return new Vector3(5f, 0f, 0f);
                case "Bip01 Spine":
                    return new Vector3(6f + 0.8f * breath, 0f, 0f);
                case "Bip01 Spine1":
                    return new Vector3(3f + 0.6f * breath, 0f, 0f);
                case "Bip01 Spine2":
                    return new Vector3(1f, 0f, 0f);
                case "Bip01 Neck":
                    return new Vector3(-3f, 0f, 0f);
                case "Bip01 Head":
                    return new Vector3(-2f + 0.8f * Mathf.Sin(a + 0.5f), 1.5f * Mathf.Sin(a * 0.5f + 0.4f), 0f);
                case "Bip01 L Thigh":
                case "Bip01 R Thigh":
                    return new Vector3(-86f, 0f, pb.side * 5f);
                case "Bip01 L Calf":
                    return new Vector3(142f, 0f, 0f);
                case "Bip01 R Calf":
                    return new Vector3(140f, 0f, 0f);
                case "Bip01 L Foot":
                    return new Vector3(-8f, 0f, 0f);
                case "Bip01 R Foot":
                    return new Vector3(-4f, 0f, 0f);
                case "Bip01 L UpperArm":
                case "Bip01 R UpperArm":
                    return new Vector3(-48f, 0f, -pb.side * 7f);
                case "Bip01 L Forearm":
                case "Bip01 R Forearm":
                    return new Vector3(-52f, 0f, 0f);
                case "Bip01 L Hand":
                case "Bip01 R Hand":
                    return new Vector3(-8f, 0f, 0f);
            }
            return Vector3.zero;
        }

        void Update()
        {
            if (!Ready || !AutoIdle) return;
            Tick(0f, false, true, Talking, Time.deltaTime);
        }

        /// <summary>由 PlayerFigure 每帧调用：按移动速度、蹲伏、离地和说话状态切换动作；离地时按竖直速度切换跳跃 / 坠落。</summary>
        public void Tick(float rate, bool crouch, bool grounded, bool talking, float dt, float verticalSpeed = 0f)
        {
            if (!Ready || _anim == null) return;

            string want = IdleKey;
            float speedMul = 1f;

            if (!grounded)
            {
                // 上升阶段播跳跃动作；下落阶段播坠落动作（循环摆动）
                if (verticalSpeed > 0.4f && _anim.GetClip(JumpKey) != null) want = JumpKey;
                else if (_anim.GetClip(FallKey) != null) want = FallKey;
                else want = IdleKey;
            }
            else if (crouch)
            {
                // 蹲着走：使用专门烘焙的蹲行动作循环（不再用站立行走并压扁身体）
                if (rate > 0.08f && _anim.GetClip(CrouchWalkKey) != null)
                {
                    want = CrouchWalkKey;
                    speedMul = Mathf.Clamp(rate * 2.0f, 0.75f, 1.45f);
                }
                else if (_anim.GetClip(CrouchKey) != null) want = CrouchKey;
                else if (rate > 0.08f && _anim.GetClip(WalkKey) != null)
                {
                    want = WalkKey;
                    speedMul = Mathf.Clamp(rate * 0.9f, 0.6f, 1.1f);
                }
                else want = IdleKey;
            }
            else if (talking && rate < 0.12f && _anim.GetClip(TalkKey) != null)
            {
                want = TalkKey;
            }
            else if (rate > 1.38f && _anim.GetClip(RunKey) != null)
            {
                want = RunKey;
                speedMul = Mathf.Clamp(0.9f + (rate - 1.38f) * 0.75f, 0.9f, 1.45f);
            }
            else if (rate > 0.05f && _anim.GetClip(WalkKey) != null)
            {
                want = WalkKey;
                speedMul = Mathf.Clamp(rate * 1.15f, 0.7f, 1.45f);
            }

            if (_anim.GetClip(want) == null) want = IdleKey;
            // 当前动作对应的贴地偏移（每个动作单独校准过脚底高度）；落地状态再额外向下贴一点
            float wantOffset;
            if (_clipGroundOffsets.TryGetValue(want, out wantOffset))
                _targetGroundOffset = wantOffset - (grounded ? GroundBias : 0f);
            if (want != _state)
            {
                _anim.CrossFade(want, 0.24f, PlayMode.StopSameLayer);
                _state = want;
                _yawFixTarget = YawFixFor(want);
            }
            AnimationState st = _anim[want];
            if (st != null) st.speed = speedMul;
        }

        /// <summary>
        /// 动作里的水平位移由 PlayerController 控制：这里只锁定根骨的水平位置与旋转，
        /// 保留竖直方向（蹲低、起伏）和骨盆的自然位移，避免蹲姿悬空或身体被压扁。
        /// </summary>
        void LateUpdate()
        {
            if (!Ready) return;
            if (_fit != null)
            {
                // 把动作里带偏的身体朝向缓缓掰回正前方（只绕竖直轴，不影响脚底贴地与肢体动作）
                _yawFix = Mathf.Lerp(_yawFix, _yawFixTarget, 1f - Mathf.Exp(-12f * Time.deltaTime));
                _fit.localRotation = Quaternion.Euler(0f, _fitYaw - _yawFix, 0f);
            }
            if (_model != null)
            {
                _groundOffset = Mathf.MoveTowards(_groundOffset, _targetGroundOffset, Time.deltaTime * 0.8f);
                _model.localPosition = _modelRestPos + new Vector3(0f, _groundOffset / Mathf.Max(0.0001f, _baseScale), 0f);
                _model.localRotation = _modelRestRot;

                // 站立 / 行走 / 蹲伏 / 蹲行 / 说话：用真实蒙皮最低点把脚底贴到地面（每 0.07 秒采样一次，
                // 不必每帧重新 BakeMesh + 遍历全部顶点，能明显减轻 CPU 压力，贴地效果几乎无差别）。
                if (_dynamicGround && (_state == IdleKey || _state == WalkKey || _state == CrouchKey || _state == CrouchWalkKey || _state == TalkKey))
                {
                    _groundProbe -= Time.deltaTime;
                    if (_groundProbe <= 0f)
                    {
                        _groundProbe = 0.07f;
                        float feetY = MinSkinnedY(_model.gameObject);
                        if (feetY < 1e8f)
                        {
                            float err = feetY - (transform.position.y - GroundBias);
                            if (Mathf.Abs(err) < 0.6f)
                            {
                                _groundOffset -= err;
                                _targetGroundOffset = _groundOffset;
                                _model.localPosition = _modelRestPos + new Vector3(0f, _groundOffset / Mathf.Max(0.0001f, _baseScale), 0f);
                            }
                        }
                    }
                }
            }
            if (_rootBone != null)
            {
                _rootBone.localRotation = _rootRestRot;
                Vector3 rigPos = transform.InverseTransformPoint(_rootBone.position);
                Vector3 drift = new Vector3(rigPos.x - _rootRestRigPos.x, 0f, rigPos.z - _rootRestRigPos.z);
                if (drift.sqrMagnitude > 0.000001f)
                    _rootBone.position -= transform.TransformVector(drift);
            }
        }
    }

    /// <summary>玩家角色（詹姆斯）：Rocketbox 写实西装男性 + 全身动作 + 原有提灯。</summary>
    public class PlayerFigure
    {
        public Transform Root;
        public bool Talking;

        RocketboxRig _rig;
        Light _lantern;

        public static PlayerFigure Build(Transform parent, Vector3 localPos)
        {
            FigMat.Init();
            PlayerFigure f = new PlayerFigure();

            GameObject root = new GameObject("PlayerFigure");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            f.Root = root.transform;

            // 写实人物模型：Business_Male_03（深色西装、背头），带走路 / 奔跑 / 待机 / 蹲伏 / 说话 / 跳跃 / 坠落动作
            f._rig = RocketboxRig.Attach(root.transform,
                "Characters/Business_Male_03/Export/Business_Male_03",
                "Business_Male_03", "m020", "m", 1.80f, true);
            // 补偿 CharacterController 胶囊体的微小离地间隙，让鞋底真正贴住地面
            f._rig.GroundBias = 0.05f;

            // 右手改为银色手掌（通过体表贴图与金属度遮罩实现，不再有手持宝石）
            // 保留一盏跟随右手位置的柔和补光，让角色在暗处依然看得清
            GameObject lightGO = new GameObject("HandFillLight");
            lightGO.transform.SetParent(f.Root, false);
            lightGO.transform.localPosition = new Vector3(0.36f, 1.02f, 0.12f);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.78f, 0.52f);
            l.range = 12f;
            l.intensity = 2.1f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            f._lantern = l;

            Prim.SetLayer(root, 10);
            Prim.StripColliders(root);
            return f;
        }

        public void SnapRoot(Vector3 pos, bool crouch)
        {
            if (Root != null) Root.position = pos;
        }

        /// <summary>切换溺水漂浮姿势（四肢朝下）与恢复普通动作。</summary>
        public void SetDrownPose(bool on)
        {
            if (_rig != null) _rig.SetDrownPose(on);
        }

        /// <summary>由 PlayerController 每帧调用：位置由控制器驱动，姿态交给 Rocketbox 动作。</summary>
        public void Animate(Vector3 feetPos, float rate, bool crouch, bool grounded, float dt, float verticalSpeed = 0f)
        {
            if (Root != null) Root.position = feetPos;
            if (_rig != null)
            {
                _rig.Talking = Talking;
                _rig.Tick(rate, crouch, grounded, Talking, dt, verticalSpeed);
            }
            if (_lantern != null && _lantern.enabled)
            {
                float flicker = 0.85f + Mathf.PerlinNoise(Time.time * 3.1f, 0.2f) * 0.3f;
                _lantern.intensity = Mathf.Lerp(_lantern.intensity, 1.45f * flicker, dt * 6f);
            }
        }

        public void LandDip(float depth)
        {
            // 写实骨架由动作本身完成落地下蹲，这里不再做程序化压缩
        }

        public void SetLantern(bool on)
        {
            if (_lantern != null) _lantern.enabled = on;
        }

        /// <summary>切换右手材质：false 为普通肉色手掌，true 为剧情之后的银色右手。</summary>
        public void SetSilverHand(bool on)
        {
            if (_rig != null) _rig.SetSilverHand(on);
        }
    }

    /// <summary>车里坐着的詹姆斯：直接复用主角的 Rocketbox 写实模型，以程序化坐姿放在驾驶位。</summary>
    public static class CarDriverBuilder
    {
        public static GameObject Build(Transform parent, Vector3 localPos)
        {
            GameObject root = new GameObject("Driver");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.identity;

            RocketboxRig rig = root.AddComponent<RocketboxRig>();
            // 1960 年代跑车的座舱是浅舱（车顶仅 1.30m），按座舱实际比例把驾驶员缩到 0.78m 高，
            // 这样头顶在车窗上沿以下、四肢都收在车内，不会从车顶 / 引擎盖 / 车底穿出来
            rig.Build("Characters/Business_Male_03/Export/Business_Male_03",
                "Business_Male_03", "m020", "m", 0.78f, false, false);
            rig.SetSeatedDrivingPose();

            Prim.SetLayer(root, 0);
            Prim.StripColliders(root);
            return root;
        }
    }

    /// <summary>卡琳（薇拉）：Rocketbox 写实女性模型，待机呼吸与说话手势动作，保留注视玩家的机制。</summary>
    public static class VeraBuilder
    {
        public static GameObject Build(Transform parent, Vector3 localPos, Vector3 euler)
        {
            FigMat.Init();
            GameObject root = new GameObject("Vera");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(euler);

            // 金发长发女性角色：Rocketbox Female_Party_01（MIT 免费写实角色库）
            RocketboxRig rig = root.AddComponent<RocketboxRig>();
            rig.Build("Characters/Female_Party_01/Export/Female_Party_01",
                "Female_Party_01", "f010", "f", 1.72f);
            rig.AutoIdle = true;

            VeraGaze gaze = root.AddComponent<VeraGaze>();
            gaze.Head = rig.HeadBone;

            Prim.SetLayer(root, 2);
            Prim.StripColliders(root);
            return root;
        }
    }
}
