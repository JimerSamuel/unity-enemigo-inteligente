using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 16f, -13f);
    [SerializeField] private Vector3 overviewPosition = new Vector3(0f, 25f, -18f);
    [SerializeField] private float smoothSpeed = 6f;
    [SerializeField] private float minZoom = 0.65f;
    [SerializeField] private float maxZoom = 1.6f;

    private bool overviewMode = true;
    private float zoomFactor = 1f;

    public bool IsOverviewMode => overviewMode;

    public void Configure(Transform followTarget)
    {
        target = followTarget;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            overviewMode = !overviewMode;
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            zoomFactor = Mathf.Clamp(zoomFactor - scroll * 0.5f, minZoom, maxZoom);
        }
    }

    private void LateUpdate()
    {
        Vector3 desiredPos;
        Vector3 lookTarget;

        if (overviewMode || target == null)
        {
            desiredPos = overviewPosition * zoomFactor;
            lookTarget = Vector3.zero;
        }
        else
        {
            desiredPos = target.position + followOffset * zoomFactor;
            lookTarget = target.position;
        }

        transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
        Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, smoothSpeed * Time.deltaTime);
    }
}
