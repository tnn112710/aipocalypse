using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
    public static partial class ADHandles
    {
        public static void DrawBoneHandle( Vector3 from, Vector3 to, Vector3 forward, float fatness = 1f, float width = 1f, float arrowOffset = 1f, float lineWidth = 1f, float fillAlpha = 0f )
        {
            Vector3 dir = ( to - from );
            float ratio = dir.magnitude / 7f; ratio *= fatness;
            float baseRatio = ratio * 0.75f * arrowOffset;
            ratio *= width;
            Quaternion rot = ( dir == Vector3.zero ? rot = Quaternion.identity : rot = Quaternion.LookRotation( dir, forward ) );
            dir.Normalize();

            Vector3 p = from + dir * baseRatio;

            if( lineWidth <= 1f )
            {
                Handles.DrawLine( from, to );
                Handles.DrawLine( to, p + rot * Vector3.right * ratio );
                Handles.DrawLine( from, p + rot * Vector3.right * ratio );
                Handles.DrawLine( to, p - rot * Vector3.right * ratio );
                Handles.DrawLine( from, p - rot * Vector3.right * ratio );
            }
            else
            {
                Handles.DrawAAPolyLine( lineWidth, from, to );
                Handles.DrawAAPolyLine( lineWidth, to, p + rot * Vector3.right * ratio );
                Handles.DrawAAPolyLine( lineWidth, from, p + rot * Vector3.right * ratio );
                Handles.DrawAAPolyLine( lineWidth, to, p - rot * Vector3.right * ratio );
                Handles.DrawAAPolyLine( lineWidth, from, p - rot * Vector3.right * ratio );
            }

            if ( fillAlpha > 0f)
            {
                Color preC = Handles.color;
                Handles.color = new Color( preC.r, preC.g, preC.b, fillAlpha * preC.a );
                Handles.DrawAAConvexPolygon( from, p + rot * Vector3.right * ratio, to, p - rot * Vector3.right * ratio, from );
                Handles.color = preC;
            }
        }

        public static void DrawBoneHandle( Vector3 from, Vector3 to, float fatness = 1f, bool faceCamera = false, float width = 1f, float arrowOffset = 1f, float lineWidth = 1f, float fillAlpha = 0f )
        {
            Vector3 forw = ( to - from ).normalized;

            if( faceCamera )
            {
                if( SceneView.lastActiveSceneView != null )
                    if( SceneView.lastActiveSceneView.camera )
                        forw = ( to - SceneView.lastActiveSceneView.camera.transform.position ).normalized;
            }

            DrawBoneHandle( from, to, forw, fatness, width, arrowOffset, lineWidth, fillAlpha );
        }

    }

}
