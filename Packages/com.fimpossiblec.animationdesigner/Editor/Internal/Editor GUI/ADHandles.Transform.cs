using UnityEngine;
using UnityEditor;

namespace FimpossibleC.AnimationDesignerInternal
{
    /// <summary> Scene view handles for editing position and rotation </summary>
    public static partial class ADHandles
    {
        public static Quaternion RotationHandle(Quaternion rotation, Vector3 position, float size = 1f, bool worldScale = false)
        {
            float handleSize = size;
            if (worldScale) handleSize = HandleUtility.GetHandleSize(position) * size;

            Color color = Handles.color;
            Handles.color = Handles.xAxisColor;
            rotation = Handles.Disc(rotation, position, rotation * Vector3.right, handleSize, true, 1f);
            Handles.color = Handles.yAxisColor;
            rotation = Handles.Disc(rotation, position, rotation * Vector3.up, handleSize, true, 1f);
            Handles.color = Handles.zAxisColor;
            rotation = Handles.Disc(rotation, position, rotation * Vector3.forward, handleSize, true, 1f);
            Handles.color = Handles.centerColor;
            rotation = Handles.Disc(rotation, position, Camera.current.transform.forward, handleSize * 1.1f, false, 0f);
            rotation = Handles.FreeRotateHandle(rotation, position, handleSize);
            Handles.color = color;
            return rotation;
        }

        public static Vector3 PositionHandle(Vector3 position, Quaternion rotation, float size = 1f, bool worldScale = false, bool freeHandle = true, bool colorize = true, float planeHandlesSize = 0.75f, bool yHandles = true)
        {
            float handleSize = size;
            if (worldScale) handleSize = HandleUtility.GetHandleSize(position) * size;

            Color color = Handles.color;

            if (freeHandle == false)
            {
                Vector3 off;
                float plsize = handleSize * 0.2f * planeHandlesSize;

                // Plane Handles
                if (colorize) Handles.color = new Color(0f, 0f, 1f, 0.85f); // XY plane
                off = rotation * ((Vector3.up + Vector3.right) * plsize);
                position = Handles.Slider2D(position + off, rotation * Vector3.forward, rotation * Vector3.right, rotation * Vector3.up, plsize, Handles.RectangleHandleCap, 0.001f) - off;

                if (yHandles)
                {
                    if (colorize) Handles.color = new Color(0.0f, 1, 0.0f, 0.75f); // XZ plane
                    off = rotation * ((Vector3.right - Vector3.forward) * plsize);
                    position = Handles.Slider2D(position + off, rotation * Vector3.up, rotation * Vector3.right, rotation * Vector3.forward, plsize, Handles.RectangleHandleCap, 0.001f) - off;
                }

                if (colorize) Handles.color = new Color(1f, 0f, 0f, 0.75f); // YZ plane
                off = rotation * (-(Vector3.forward + Vector3.down) * plsize);
                position = Handles.Slider2D(position + off, rotation * Vector3.right, rotation * Vector3.up, rotation * Vector3.forward, plsize, Handles.RectangleHandleCap, 0.001f) - off;
            }

            if (colorize) Handles.color = Handles.xAxisColor;
            position = Handles.Slider(position, rotation * Vector3.right, handleSize, Handles.ArrowHandleCap, 0.001f);

            if (yHandles)
            {
                if (colorize) Handles.color = Handles.yAxisColor;
                position = Handles.Slider(position, rotation * Vector3.up, handleSize, Handles.ArrowHandleCap, 0.001f);
            }

            if (colorize) Handles.color = Handles.zAxisColor;
            position = Handles.Slider(position, rotation * Vector3.forward, handleSize, Handles.ArrowHandleCap, 0.001f);

            if (freeHandle)
            {
                Handles.color = Handles.centerColor;
                Vector3 prePos = position;
                position = Handles.FreeMoveHandle(position, handleSize * 0.15f, Vector3.one * 0.001f, Handles.RectangleHandleCap);
                if (yHandles == false) position.y = prePos.y;
            }

            Handles.color = color;

            return position;
        }
    }

}
