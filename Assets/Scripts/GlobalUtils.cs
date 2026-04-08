using UnityEngine;

public static class GlobalUtils
{
    public static Vector2 ToXZ(Vector3 v) {
        return new Vector2(v.x, v.z);
    }
}