using UnityEngine;

public class FollowTargetUI : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, -0.75f, 0f);

    private Camera mainCam;

    private void Start()
    {
        mainCam = Camera.main;
        if (target == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }
    }

    private void LateUpdate()
    {
        if (target == null || mainCam == null) return;
        transform.position = mainCam.WorldToScreenPoint(target.position + worldOffset);
    }
}