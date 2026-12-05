using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    /// <summary>
    /// Class which contains many helpful methods which operates on Vectors and Quaternions or some other floating point maths
    /// </summary>
    public static class ADMath
    {

        #region Rotations and directions

        public static bool VIsZero( this Vector3 vec )
        {
            if( vec.sqrMagnitude == 0f ) return true; return false;
            //if (vec.x != 0f) return false; if (vec.y != 0f) return false; if (vec.z != 0f) return false; return true;
        }

        #endregion

        #region Just Rotations related

        /// <summary>
        /// Locating world rotation in local space of parent transform
        /// </summary>
        public static Quaternion QToLocal( this Quaternion parentRotation, Quaternion worldRotation )
        {
            return Quaternion.Inverse( parentRotation ) * worldRotation;
        }

        public static bool QIsZero( this Quaternion rot )
        {
            if( rot.x != 0f ) return false; if( rot.y != 0f ) return false; if( rot.z != 0f ) return false; return true;
        }

        public static bool QIsSame( this Quaternion rot1, Quaternion rot2 )
        {
            if( rot1.x != rot2.x ) return false; if( rot1.y != rot2.y ) return false; if( rot1.z != rot2.z ) return false; if( rot1.w != rot2.w ) return false; return true;
        }

        /// <summary> Wrapping angle (clamping in +- 360) </summary>
        public static float WrapAngle( float angle )
        {
            angle %= 360;
            if( angle > 180 ) return angle - 360;
            return angle;
        }

        public static Vector3 WrapVector( Vector3 angles )
        { return new Vector3( WrapAngle( angles.x ), WrapAngle( angles.y ), WrapAngle( angles.z ) ); }

        #endregion

    }

}
