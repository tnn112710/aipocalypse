using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    [ExecuteAlways]
    public class ADSamples_RootedCamera : MonoBehaviour
    {
        public Vector3 RootPosition;
        public Quaternion RootRotaiton;
        public Transform ToFollow;
        [Space(4)]
        public Vector3 FollowVulnerability = new Vector3(1f, 1f, 1f);
        [Range(0f, 1f)] public float FollowSmoothing = 0.1f;
        [Space(4)]
        [Range(0f, 1f)] public float RotationLookAtPower = 0.0f;
        [Range(0f, 1f)] public float RotationSmoothing = 0.1f;
        [Space(4)]
        public bool UpdateInEditor = false;

        [SerializeField, HideInInspector] private Vector3 followOrigin;
        [SerializeField, HideInInspector] private Transform followOriginTarget;

        private Vector3 positionVelocity;
        private Quaternion rotationVelocity;

#if UNITY_EDITOR
        private double lastEditorUpdate;
#endif

        private void Reset()
        {
            CaptureRoot();
        }

        private void OnEnable()
        {
            if (Quaternion.Dot(RootRotaiton, RootRotaiton) < 0.0001f)
                CaptureRoot();
            else if (followOriginTarget != ToFollow)
                CaptureFollowOrigin();

#if UNITY_EDITOR
            lastEditorUpdate = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.update += EditorUpdate;
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= EditorUpdate;
#endif
            positionVelocity = Vector3.zero;
            rotationVelocity = new Quaternion();
        }

        private void LateUpdate()
        {
            if (Application.IsPlaying(gameObject)) UpdateCamera(Time.deltaTime);
        }

        private void CaptureRoot()
        {
            RootPosition = transform.position;
            RootRotaiton = transform.rotation;
            CaptureFollowOrigin();
            rotationVelocity = new Quaternion();
        }

        private void CaptureFollowOrigin()
        {
            followOriginTarget = ToFollow;
            followOrigin = ToFollow ? ToFollow.position : Vector3.zero;
            positionVelocity = Vector3.zero;
        }

        private void UpdateCamera(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (followOriginTarget != ToFollow) CaptureFollowOrigin();

#if UNITY_EDITOR
            Vector3 previousPosition = transform.position;
            Quaternion previousRotation = transform.rotation;
#endif

            Vector3 targetPosition = RootPosition;

            if (ToFollow)
                targetPosition += Vector3.Scale(ToFollow.position - followOrigin, FollowVulnerability);

            if (FollowSmoothing <= 0f)
            {
                transform.position = targetPosition;
                positionVelocity = Vector3.zero;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, targetPosition,
                    ref positionVelocity, FollowSmoothing, Mathf.Infinity, deltaTime);
            }

            Quaternion targetRotation = RootRotaiton;
            if (ToFollow && RotationLookAtPower > 0f)
            {
                Vector3 lookDirection = ToFollow.position - transform.position;

                if (lookDirection.sqrMagnitude > 0.000001f)
                    targetRotation = Quaternion.Slerp(RootRotaiton,
                        Quaternion.LookRotation(lookDirection), Mathf.Clamp01(RotationLookAtPower));
            }

            if (RotationSmoothing <= 0f)
            {
                transform.rotation = targetRotation;
                rotationVelocity = new Quaternion();
            }
            else
            {
                transform.rotation = SmoothDampRotation(transform.rotation, targetRotation, ref rotationVelocity, RotationSmoothing, deltaTime);
            }

#if UNITY_EDITOR
            if (!Application.isPlaying && (transform.position != previousPosition || transform.rotation != previousRotation))
                UnityEditor.SceneView.RepaintAll();
#endif
        }

        static Quaternion SmoothDampRotation( Quaternion current, Quaternion target, ref Quaternion velocityRef, float duration, float delta )
        {
            return SmoothDampRotation( current, target, ref velocityRef, duration, Mathf.Infinity, delta );
        }

        static Quaternion SmoothDampRotation( Quaternion current, Quaternion target, ref Quaternion velocityRef, float duration, float maxSpeed, float delta )
        {
            float dot = Quaternion.Dot( current, target );
            float sign = dot > 0f ? 1f : -1f;
            target.x *= sign;
            target.y *= sign;
            target.z *= sign;
            target.w *= sign;

            Vector4 smoothVal = new Vector4(
                Mathf.SmoothDamp( current.x, target.x, ref velocityRef.x, duration, maxSpeed, delta ),
                Mathf.SmoothDamp( current.y, target.y, ref velocityRef.y, duration, maxSpeed, delta ),
                Mathf.SmoothDamp( current.z, target.z, ref velocityRef.z, duration, maxSpeed, delta ),
                Mathf.SmoothDamp( current.w, target.w, ref velocityRef.w, duration, maxSpeed, delta ) ).normalized;

            Vector4 correction = Vector4.Project( new Vector4( velocityRef.x, velocityRef.y, velocityRef.z, velocityRef.w ), smoothVal );
            velocityRef.x -= correction.x;
            velocityRef.y -= correction.y;
            velocityRef.z -= correction.z;
            velocityRef.w -= correction.w;

            return new Quaternion( smoothVal.x, smoothVal.y, smoothVal.z, smoothVal.w );
        }

#if UNITY_EDITOR
        private void EditorUpdate()
        {
            double now = UnityEditor.EditorApplication.timeSinceStartup;
            float deltaTime = Mathf.Clamp((float)(now - lastEditorUpdate), 0f, 0.1f);

            lastEditorUpdate = now;

            if (Application.isPlaying || !UpdateInEditor || !isActiveAndEnabled ||
                UnityEditor.EditorUtility.IsPersistent(gameObject)) return;

            UpdateCamera(deltaTime);
        }

        [UnityEditor.CanEditMultipleObjects]
        [UnityEditor.CustomEditor(typeof( ADSamples_RootedCamera ) )]
        public class ADSamples_RootedCameraEditor : UnityEditor.Editor
        {
            public override void OnInspectorGUI()
            {
                DrawDefaultInspector();
                GUILayout.Space(4f);

                if (GUILayout.Button("Root Current Pos and Rot"))
                {
                    foreach (Object selected in targets)
                    {
                        ADSamples_RootedCamera camera = (ADSamples_RootedCamera)selected;
                        UnityEditor.Undo.RecordObject(camera, "Root Camera");
                        camera.CaptureRoot();
                        UnityEditor.EditorUtility.SetDirty(camera);
                    }
                }
            }
        }
#endif
    }
}
