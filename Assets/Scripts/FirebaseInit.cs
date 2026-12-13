using UnityEngine;
using Firebase;
using Firebase.Crashlytics;

public class FirebaseInit : MonoBehaviour
{
    void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                FirebaseApp.Create();
                Crashlytics.IsCrashlyticsCollectionEnabled = true;
                Debug.Log("Firebase baþlatýldý.");
            }
            else
            {
                Debug.LogError("Firebase baþlatýlamadý: " + task.Result);
            }
        });
    }
}