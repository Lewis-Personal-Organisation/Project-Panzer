using System;
using System.Reflection;
using Unity.Collections;
using UnityEngine;
using Unity.Collections.LowLevel.Unsafe;

public static class Extensions
{
    #region Float

    public static bool IsNearZero(this float value) => Mathf.Abs(value) < Mathf.Epsilon && Mathf.Abs(value) > -Mathf.Epsilon;
    public static bool IsNearValue(this float value, float target, float range) => Mathf.Abs(value) >= Mathf.Abs(target) - Mathf.Abs(range) &&
                                                                                   Mathf.Abs(value) <= Mathf.Abs(target) + Mathf.Abs(range);

    #endregion

    #region Vector3

    public static Vector3 Clamp(Vector3 original, float maxX, float maxY, float maxZ)
    {
        return new Vector3(Mathf.Clamp(original.x, original.x, maxX),
            Mathf.Clamp(original.y, original.y, maxY),
            Mathf.Clamp(original.z, original.z, maxZ));
    }
    public static Vector3 ReplaceX(this Vector3 original, float x)
    {
        return new Vector3(x, original.y, original.z);
    }
    public static Vector3 ReplaceY(this Vector3 original, float y)
    {
        return new Vector3(original.x, y, original.z);
    }
    public static Vector3 ReplaceZ(this Vector3 original, float z)
    {
        return new Vector3(original.x, original.y, z);
    }
    public static Vector3 Abs(this Vector3 v)
    {
        return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
    public static Vector2 Abs(this Vector2 v)
    {
        return new Vector2(Mathf.Abs(v.x), Mathf.Abs(v.y));
    }

    #endregion

    #region Colliders

    #region Box Colliders

    /// <summary>
    /// The ReflectResult struct. Contains info about a shell Ricochet
    /// </summary>
    [Serializable]
    public struct ReflectResult
    {
        public bool ricochet;
        public float hitAngle;
        public Vector3 direction;
        public BoxColliderHitSide hitSide;
    }

    /// <summary>
    /// Returns a point within the Box collider
    /// Uses values 0 to 1 where 0 and 1 are the respective opposite edges of the box.
    /// For example 'x = -1' is the left x-axis edge
    /// /// </summary>
    public static Vector3 PointAlongBounds(this BoxCollider box, float x = 0.5F, float y = 0.5F, float z = 0.5F)
    {
        Vector3 point = Vector3.zero;
        point.x = Mathf.Lerp(-box.size.x / 2, box.size.x / 2, x);
        point.y = Mathf.Lerp(-box.size.y / 2, box.size.y / 2, y);
        point.z = Mathf.Lerp(-box.size.z / 2, box.size.z / 2, z);

        return box.transform.TransformPoint(box.center + point);
    }
    
    /// <summary>
    /// Returns the surface normal vector in LOCAL space relative to the BoxCollider.
    /// </summary>
    public static Vector3 ClosestSideLocal(this BoxCollider boxCollider, Vector3 worldPos)
    {
        // Convert hit point to local space relative to center
        Vector3 localPos = boxCollider.transform.InverseTransformPoint(worldPos) - boxCollider.center;

        // Scale relative to half-extents
        Vector3 halfSize = boxCollider.size * 0.5f;
        float x = halfSize.x > 0 ? localPos.x / halfSize.x : 0;
        float y = halfSize.y > 0 ? localPos.y / halfSize.y : 0;
        float z = halfSize.z > 0 ? localPos.z / halfSize.z : 0;

        float absX = Mathf.Abs(x);
        float absY = Mathf.Abs(y);
        float absZ = Mathf.Abs(z);

        // Identify dominant axis
        if (absX > absY && absX > absZ)
            return new Vector3(Mathf.Sign(x), 0f, 0f);
        if (absY > absZ)
            return new Vector3(0f, Mathf.Sign(y), 0f);
    
        return new Vector3(0f, 0f, Mathf.Sign(z));
    }
    

    public enum BoxColliderHitSide
    {
        Front,
        Right,
        Back,
        Left
    }
    
    /// <summary>
    /// Correctly calculates ricochet reflection vectors in World Space.
    /// </summary>
    public static ReflectResult ReflectResultForDirection(this BoxCollider boxCollider, Vector3 hitPoint, Vector3 incomingDirection, float minAngleForRicochet)
    {
        // 1. Get face normal in Local Space, then convert to World Space
        Vector3 localNormal = boxCollider.ClosestSideLocal(hitPoint);
        Vector3 surfaceNormal = boxCollider.transform.TransformDirection(localNormal).normalized;

        Vector3 inDirNormalized = incomingDirection.normalized;

        // 2. Angle between incoming trajectory and face normal
        float hitAngle = Vector3.Angle(inDirNormalized, -surfaceNormal);
        bool didReflect = hitAngle > minAngleForRicochet;

        // 3. Determine vehicle hit side relative to local normal
        BoxColliderHitSide boxColliderHitSide = BoxColliderHitSide.Front;
        if (localNormal.z > 0.5f) boxColliderHitSide = BoxColliderHitSide.Front;
        else if (localNormal.z < -0.5f) boxColliderHitSide = BoxColliderHitSide.Back;
        else if (localNormal.x > 0.5f) boxColliderHitSide = BoxColliderHitSide.Right;
        else if (localNormal.x < -0.5f) boxColliderHitSide = BoxColliderHitSide.Left;
        
        // OPTIONAL TOP OR BOTTOM IF EVER NEEDED
        // else if (localNormal.y > 0.5f) boxColliderHitSide = BoxColliderHitSide.Top;
        // else if (localNormal.y < -0.5f) boxColliderHitSide = BoxColliderHitSide.Bottom;

        // 4. Calculate Vector Reflection
        Vector3 reflectDir = Vector3.Reflect(inDirNormalized, surfaceNormal);

        return new ReflectResult
        {
            ricochet = didReflect,
            hitAngle = hitAngle,
            direction = didReflect ? reflectDir : surfaceNormal,
            hitSide = boxColliderHitSide
        };
    }

    #endregion

    #endregion

    #region Transform

    // public static Vector3 OrbitAroundY(this Transform t, Vector3 orbitOffset, Vector3 target, float angle)
    // {
    //     orbitOffset = Quaternion.AngleAxis(angle, Vector3.up) * orbitOffset;
    //     t.position = target + orbitOffset;
    //     return orbitOffset;
    // }

    // The 'this' keyword attaches this function to the Transform class
    public static bool MoveTowards(this Transform transform, Vector3 target, float maxDistDelta)
    {
        Vector3 currentPosition = transform.position;
        Vector3 direction = target - currentPosition;
        float dist = direction.magnitude;

        // Check if we are already there or will arrive this frame
        if (dist <= maxDistDelta || dist == 0f)
        {
            transform.position = target;
            return true; // Returns true to signify it reached the destination
        }

        // Move the transform closer
        transform.position = currentPosition + (direction / dist) * maxDistDelta;
        return false; // Returns false because it is still moving
    }

    #endregion

    #region Rigidbody

    public static void PivotAroundPoint(this Rigidbody rb, Vector3 positionOffset, Vector3 axis, float forceMagnitude)
    {
        Vector3 pivotDirection = positionOffset - rb.position;
        Vector3 perpendicular = Vector3.Cross(axis, pivotDirection).normalized;
        rb.AddForce(perpendicular * forceMagnitude, ForceMode.Force);
        UnityEngine.Debug.Log(perpendicular * forceMagnitude);
    }

    #endregion

    #region Camera

    private static Plane[] planes = new Plane[6];
    /// <summary>
    /// Check if the camera can see the bounds of a Mesh
    /// </summary>
    /// <param name="renderer">The renderer holding the mesh</param>
    /// <param name="camera">The target Camera</param>
    /// <returns></returns>
    public static bool CanSeeBounds(this Camera camera, Renderer renderer)
    {
        if (!renderer)
            return false;

        if (!renderer.enabled)
            return false;

        if (!renderer.gameObject.activeInHierarchy)
            return false;

        planes = GeometryUtility.CalculateFrustumPlanes(camera);

        return GeometryUtility.TestPlanesAABB(planes, renderer.bounds);
    }

    #endregion

    #region FixedStringBytes

    public static bool TryAppendChar(ref FixedString32Bytes str, char c)
    {
        // Compute UTF-8 byte length for the character
        int requiredBytes = char.IsHighSurrogate(c) || char.IsLowSurrogate(c) ? 2 : (c > 0x7F ? 2 : 1);

        // Check if there is enough space remaining (Capacity - Length)
        if (str.Capacity - str.Length >= requiredBytes)
        {
            str.Append(c);
            return true;
        }

        return false; // Not enough room, handled safely without throwing
    }

    public static unsafe bool TryPrependByte(ref this FixedString32Bytes str, byte value)
    {
        if (str.Length >= str.Capacity) return false;

        byte* ptr = str.GetUnsafePtr();

        if (str.Length > 0)
        {
            UnsafeUtility.MemMove(ptr + 1, ptr, str.Length);
        }

        ptr[0] = value;
        str.Length++;

        return true;
    }
    
    public static unsafe bool TryRemoveFirstByte(ref this FixedString32Bytes str)
    {
        if (str.Length == 0) return false;

        byte* ptr = str.GetUnsafePtr();
        int newLength = str.Length - 1;

        if (newLength > 0)
        {
            // Shift remaining bytes left by 1 byte
            UnsafeUtility.MemMove(ptr, ptr + 1, newLength);
        }

        str.Length = (ushort)newLength;
        return true;
    }
    
    public static void Split(this FixedString32Bytes input, char delimiter, ref NativeList<FixedString32Bytes> results)
    {
        results.Clear();
        
        FixedString32Bytes currentPiece = default;
        
        // Loop through each UTF-8 rune/character in the fixed string
        foreach (var rune in input)
        {
            // Convert rune to uint value for comparison with the character
            if (rune.value == delimiter)
            {
                // Push the current slice to the results and clear for the next part
                results.Add(currentPiece);
                currentPiece.Clear();
            }
            else
            {
                // Append non-delimiter characters to the current slice
                currentPiece.Append(rune);
            }
        }

        // Add the remaining string slice after the last delimiter
        results.Add(currentPiece);
    }

    #endregion

    public static class Debug
    {
        /// <summary>
        /// Clears the Unity Console Window
        /// </summary>
        public static void ClearConsole()
        {
            #if UNITY_EDITOR
            var assembly = Assembly.GetAssembly(typeof(UnityEditor.Editor));
            var type = assembly.GetType("UnityEditor.LogEntries");
            var method = type.GetMethod("Clear");
            method.Invoke(new object(), null);
            #endif
        }
    }
}
