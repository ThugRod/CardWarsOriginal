using UnityEngine;

/// Pictures made for 16:9 leave gaps at the sides of wide phones. Enlarges one until it covers the whole screen. What no
/// longer fits is cut off at the bottom, because the titles are at the top.
public static class ScreenFill
{
	public static void Cover(UIWidget picture)
	{
		Camera camera = NGUITools.FindCameraForLayer(picture.gameObject.layer);
		if (camera == null || !camera.orthographic)
		{
			return;
		}
		Vector3 size = picture.transform.lossyScale;
		if (size.x <= 0f || size.y <= 0f)
		{
			return;
		}
		float height = camera.orthographicSize * 2f;
		float grow = Mathf.Max(height * camera.aspect / size.x, height / size.y);
		if (grow > 1f)
		{
			Vector3 scale = picture.transform.localScale;
			picture.transform.localScale = new Vector3(scale.x * grow, scale.y * grow, scale.z);
			size *= grow;
		}
		Vector3 position = picture.transform.position;
		position.y = camera.transform.position.y + (height - size.y) / 2f;
		picture.transform.position = position;
	}
}
