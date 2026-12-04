using System.Collections.Generic;
using UnityEngine;

public class BounceItemEffect : MonoBehaviour
{
    private Vector3 originalScale;
    private float randOffset;

    void Start()
    {
        originalScale = transform.localScale;
        randOffset = Random.Range(0f, 100f); // Giúp các vật phẩm không bị nhún nhảy giống hệt nhau cùng nhịp

        // Tự động đẩy thứ tự hiển thị lên trên
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sortingOrder <= 0)
        {
            sr.sortingOrder = 5;
        }
    }

    void Update()
    {
        // Hiệu ứng "nhịp thở" (bouncing) nhẹ nhàng dập dềnh
        float scaleOffset = Mathf.Sin(Time.time * 4f + randOffset) * 0.08f;
        transform.localScale = originalScale * (1f + scaleOffset);
    }
}