using UnityEngine;

namespace Silence
{
    /// <summary>可攀爬面：位于此体积内按住空格向上攀，到顶自动翻上平台。体积本地 +Z 需朝向墙外。</summary>
    public class ClimbVolume : MonoBehaviour
    {
        static readonly Collider[] _buf = new Collider[8];

        public Transform MantleTarget;
        public float ClimbHeight = 6f;
        public bool Enabled = true;
        public float LateralLimit = 1.6f;

        public Vector3 Inward { get { return -transform.forward; } }
        public Vector3 WallRight { get { return transform.right; } }

        public float MantleY
        {
            get { return MantleTarget != null ? MantleTarget.position.y : transform.position.y + ClimbHeight; }
        }

        public Vector3 MantlePoint
        {
            get
            {
                if (MantleTarget != null) return MantleTarget.position;
                return transform.position + Vector3.up * ClimbHeight + transform.forward * 0.9f;
            }
        }

        public static ClimbVolume Find(Vector3 worldPos)
        {
            int n = Physics.OverlapSphereNonAlloc(worldPos, 1.5f, _buf, 1 << 9, QueryTriggerInteraction.Collide);
            ClimbVolume best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                ClimbVolume cv = _buf[i].GetComponent<ClimbVolume>();
                if (cv == null || !cv.Enabled) continue;
                float d = (cv.transform.position - worldPos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = cv; }
            }
            return best;
        }

        public static ClimbVolume Create(Transform parent, Vector3 localPos, Vector3 size, Quaternion localRot, Vector3 mantleLocal)
        {
            GameObject go = new GameObject("ClimbVolume");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            go.layer = 9;
            ClimbVolume cv = go.AddComponent<ClimbVolume>();
            GameObject mt = new GameObject("MantleTarget");
            mt.transform.SetParent(parent, false);
            mt.transform.localPosition = mantleLocal;
            cv.MantleTarget = mt.transform;
            cv.ClimbHeight = mantleLocal.y - localPos.y;
            return cv;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            BoxCollider bc = GetComponent<BoxCollider>();
            Gizmos.DrawWireCube(Vector3.zero, bc != null ? bc.size : Vector3.one);
        }
    }
}
