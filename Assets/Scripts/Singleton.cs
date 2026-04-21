using UnityEngine;

public class Singleton<T>:MonoBehaviour where T : MonoBehaviour
{
    static T inst;
    public static T Inst {
        get {
            if (inst == null)
                inst = FindFirstObjectByType<T>();
            return inst;
        }
    }
    protected virtual void Awake() {
        inst=this as T;
    }
}