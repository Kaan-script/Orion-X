// Assets/ORION-X/Scripts/BillboardFace.cs
using UnityEngine;

namespace ORIONX
{
    // StarPrefab icindeki StarLabel child objesine eklenir.
    // Etiketin her zaman kameraya bakmesini saglar.
    public class BillboardFace : MonoBehaviour
    {
        void LateUpdate()
        {
            if (Camera.main != null)
                transform.LookAt(Camera.main.transform.position);
        }
    }
}