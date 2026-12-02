using UnityEngine;
using System.Collections;


public class MouseLookScript : MonoBehaviour {

	[HideInInspector]
	public Transform myCamera;
	/*
	 * Hiding the cursor.
	 */
	void Awake(){
		// WebGL requires a real user gesture for pointer lock. The Arabic start
		// overlay button requests it instead; locking here throws WrongDocumentError.
#if !UNITY_WEBGL
		Cursor.lockState = CursorLockMode.Locked;
#endif
		myCamera = GameObject.FindGameObjectWithTag("MainCamera").transform;
	}

	/*
	* Locking the mouse if pressing L.
	* Triggering the headbob camera omvement if player is faster than 1 of speed
	*/
	void  Update(){

		MouseInputMovement();

		if (Input.GetKeyDown (KeyCode.L)) {
			Cursor.lockState = CursorLockMode.Locked;

		}
		deltaTime += (Time.deltaTime - deltaTime) * 0.1f;

		if(GetComponent<PlayerMovementScript>().currentSpeed > 1)
			HeadMovement ();

	}

	[Header("Z Rotation Camera")]
	[HideInInspector] public float timer;
	[HideInInspector] public int int_timer;
	[HideInInspector] public float zRotation;
	[HideInInspector] public float wantedZ;
	[HideInInspector] public float timeSpeed = 2;

	[HideInInspector] public float timerToRotateZ;
	/*
	* Switching Z rotation and applying to camera in camera Rotation().
	*/
	void HeadMovement(){
		timer += timeSpeed * Time.deltaTime;
		int_timer = Mathf.RoundToInt (timer);
		if (int_timer % 2 == 0) {
			wantedZ = -1;
		} else {
			wantedZ = 1;
		}

		zRotation = Mathf.Lerp (zRotation, wantedZ, Time.deltaTime * timerToRotateZ);
	}
	[Tooltip("Current mouse sensivity, changes in the weapon properties")]
	public float mouseSensitvity = 0;
	[HideInInspector]
	public float mouseSensitvity_notAiming = 300;
	[HideInInspector]
	public float mouseSensitvity_aiming = 50;

/*
* FixedUpdate()
* If aiming set the mouse sensitvity from our variables and vice versa.
*/
void FixedUpdate(){

	/*
	 * Reduxing mouse sensitvity if we are aiming.
	 */
	if(Input.GetAxis("Fire2") != 0){
		mouseSensitvity = mouseSensitvity_aiming;
	}
	else if(GetComponent<PlayerMovementScript>().maxSpeed > 5){
		mouseSensitvity = mouseSensitvity_notAiming;
	}
	else{
		mouseSensitvity = mouseSensitvity_notAiming;
	}


	ApplyingStuff();


}


private float rotationYVelocity, cameraXVelocity;
[Tooltip("Speed that determines how much camera rotation will lag behind mouse movement.")]
public float yRotationSpeed, xCameraSpeed;

[HideInInspector]
public float wantedYRotation;
[HideInInspector]
public float currentYRotation;

[HideInInspector]
public float wantedCameraXRotation;
[HideInInspector]
public float currentCameraXRotation;

[Tooltip("Top camera angle.")]
public float topAngleView = 60;
[Tooltip("Minimum camera angle.")]
public float bottomAngleView = -45;
/*
 * Upon mouse movenet it increases/decreased wanted value. (not actually moving yet)
 * Clamping the camera rotation X to top and bottom angles.
 */
void MouseInputMovement(){

	float mouseX = Input.GetAxis("Mouse X");
	float mouseY = Input.GetAxis("Mouse Y");

	#if UNITY_ANDROID || UNITY_IOS
	if (Input.touchCount > 0)
	{
		foreach (Touch touch in Input.touches)
		{
			// Check if touch is on the right side of the screen (not on the joystick)
			if (touch.position.x > Screen.width * 0.4f)
			{
				if (touch.phase == TouchPhase.Moved)
				{
					// Adjust sensitivity for touch. DeltaPosition is in pixels, so we scale it down.
					mouseX = touch.deltaPosition.x * 0.1f; 
					mouseY = touch.deltaPosition.y * 0.1f;
				}
			}
		}
	}
	#endif

	wantedYRotation += mouseX * mouseSensitvity;

	// ROTATION LOCK: Disable vertical rotation on mobile/joystick to prevent flipping
	if (!IsMobile())
	{
		wantedCameraXRotation -= mouseY * mouseSensitvity;
	}
	else
	{
		wantedCameraXRotation -= mouseY * mouseSensitvity * 0.5f; // Slower vertical look on mobile
	}
	
	wantedCameraXRotation = Mathf.Clamp(wantedCameraXRotation, bottomAngleView, topAngleView);
}

	/*
	 * Smoothing the wanted movement.
	 * Applying the camera wanted rotation to its transform.
	 */
	void ApplyingStuff(){
		currentYRotation = Mathf.SmoothDamp(currentYRotation, wantedYRotation, ref rotationYVelocity, yRotationSpeed);
		currentCameraXRotation = Mathf.SmoothDamp(currentCameraXRotation, wantedCameraXRotation, ref cameraXVelocity, xCameraSpeed);

		transform.rotation = Quaternion.Euler(0, currentYRotation, 0);
		myCamera.localRotation = Quaternion.Euler(currentCameraXRotation, 0, zRotation);
	}


float deltaTime = 0.0f;
[Tooltip("Shows FPS in top left corner (disabled on WebGL player builds).")]
public bool showFps = false;
/*
* Shows fps if its set to true.
*/
void OnGUI(){

	if(showFps && Application.platform != RuntimePlatform.WebGLPlayer){
		FPSCounter();
	}

}
/*
* Calculating real fps because unity status tab shows too much fps even when its not that mutch so i made my own.
*/
void FPSCounter(){
	int w = Screen.width, h = Screen.height;

	GUIStyle style = new GUIStyle();

	Rect rect = new Rect(0, 0, w, h * 2 / 100);
	style.alignment = TextAnchor.UpperLeft;
	style.fontSize = h * 2 / 100;
	style.normal.textColor = Color.white;
	float dt = Mathf.Max(deltaTime, 0.0001f);
	float msec = dt * 1000.0f;
	float fps = 1.0f / dt;
	string text = string.Format("{0:0.0} ms ({1:0} fps)", msec, fps);
	GUI.Label(rect, text, style);
}
	public bool IsMobile()
	{
#if UNITY_ANDROID || UNITY_IOS || UNITY_WP8 || UNITY_WP_8_1
		return true;
#else
		return false;
#endif
	}

}
