// Assets/ORION-X/Scripts/StarTouchHandler.cs
// StarPrefab'a eklenir. Yildiza dokunulunca UIManager.ShowStarInfo() cagirilir.
using UnityEngine;

namespace ORIONX
{
    public class StarTouchHandler : MonoBehaviour
    {
        // StarARManager tarafindan doldurulur
        [HideInInspector] public StarData starData;

        void OnMouseDown()
        {
            // Editor ve telefon ikisinde de calýsýr
            if (starData != null)
                UIManager.Instance.ShowStarInfo(starData);
        }
    }
}