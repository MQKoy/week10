using System.Collections;
using UnityEngine;

public class RaceManager : MonoBehaviour
{
    public enum State { Menu, Countdown, Racing, Finished, Showcase }

    [Header("Cars (menu order)")]
    public GameObject[] carPrefabs;

    [Header("Map")]
    public Transform startPoint;
    public FinishLine finishLine;
    [Tooltip("Leave this box and the car goes back to the start.")]
    public Bounds courseBounds = new Bounds(new Vector3(0f, 40f, 90f), new Vector3(40f, 100f, 230f));

    [Header("Camera")]
    public Camera cam;
    public FollowCamera followCamera;
    public Vector3 menuCameraOffset = new Vector3(0f, 1.8f, -7f);

    public State CurrentState { get; private set; }
    public int SelectedIndex => selected;

    public void OpenMenu() { ShowMenu(); }

    RaceUI ui;
    GameObject carObject;
    RaycastCarController car;
    CarProfile profile;
    int selected;
    float raceStartTime;
    bool timerRunning;
    bool showcaseDone;
    float lastFlipTime;
    Coroutine routine;

    void Start()
    {
        if (carPrefabs == null || carPrefabs.Length == 0 || startPoint == null)
        {
            Debug.LogError("RaceManager needs car prefabs and a start point. Run Tools > Build Racing Car.");
            enabled = false;
            return;
        }

        if (cam == null) cam = Camera.main;
        if (followCamera == null && cam != null) followCamera = cam.GetComponent<FollowCamera>();

        ui = gameObject.AddComponent<RaceUI>();
        ui.Build(this, carPrefabs);

        if (finishLine != null) finishLine.onCrossed = OnCrossedFinish;
        ShowMenu();
    }

    void Update()
    {
        switch (CurrentState)
        {
            case State.Menu:
                MenuUpdate();
                break;

            case State.Countdown:
            case State.Racing:
                if (GameInput.Back()) { ShowMenu(); return; }
                HudUpdate();
                if (CurrentState == State.Racing && !courseBounds.Contains(car.transform.position))
                    Respawn();
                break;

            case State.Finished:
                if (GameInput.Confirm()) StartRace(selected);
                else if (GameInput.Back()) ShowMenu();
                break;

            case State.Showcase:
                ShowcaseUpdate();
                break;
        }
    }

    void MenuUpdate()
    {
        if (carObject != null)
            carObject.transform.Rotate(0f, 25f * Time.deltaTime, 0f, Space.World);

        int count = carPrefabs.Length;
        if (GameInput.Left()) PreviewCar((selected + count - 1) % count);
        if (GameInput.Right()) PreviewCar((selected + 1) % count);
        for (int n = 1; n <= count && n <= 3; n++)
            if (GameInput.Number(n)) PreviewCar(n - 1);

        if (GameInput.Confirm()) StartRace(selected);
        if (GameInput.Showcase()) StartShowcase();
    }

    void ShowMenu()
    {
        StopRoutine();
        CurrentState = State.Menu;
        timerRunning = false;

        if (followCamera != null) followCamera.enabled = false;
        SpawnCar(selected, true);
        ui.ShowMenu(selected, Leaderboard.Load());

        if (cam != null)
        {
            cam.transform.position = startPoint.TransformPoint(menuCameraOffset);
            cam.transform.LookAt(startPoint.position + Vector3.down * 0.6f);
        }
    }

    public void PreviewCar(int index)
    {
        if (CurrentState != State.Menu) return;
        selected = index;
        SpawnCar(selected, true);
        ui.SetSelected(selected);
    }

    public void StartRace(int index)
    {
        StopRoutine();
        selected = index;
        SpawnCar(index, false);
        AttachCamera();
        ui.ShowHud(profile.displayName);
        routine = StartCoroutine(CountdownRoutine());
    }

    IEnumerator CountdownRoutine()
    {
        CurrentState = State.Countdown;
        timerRunning = false;
        ui.SetTimer(0f);
        car.inputLocked = true;

        for (int i = 3; i > 0; i--)
        {
            ui.SetBanner(i.ToString());
            yield return new WaitForSeconds(1f);
        }

        ui.SetBanner("GO!");
        CurrentState = State.Racing;
        car.inputLocked = false;
        raceStartTime = Time.time;
        timerRunning = true;

        yield return new WaitForSeconds(0.8f);
        ui.SetBanner("");
        routine = null;
    }

    void Respawn()
    {
        StopRoutine();
        ui.Toast("Out of bounds - back to the start!", 2.5f);
        car.TeleportTo(startPoint.position + Vector3.up * profile.GroundOffset, startPoint.rotation);
        if (followCamera != null) followCamera.Snap();
        routine = StartCoroutine(CountdownRoutine());
    }

    void OnCrossedFinish(RaycastCarController who)
    {
        if (who == null || who != car) return;

        if (CurrentState == State.Racing)
        {
            float time = Time.time - raceStartTime;
            timerRunning = false;
            CurrentState = State.Finished;
            car.inputLocked = true;

            ui.SetTimer(time);
            int rank = Leaderboard.Add(time, profile.displayName);
            ui.ShowResults(time, profile.displayName, rank, Leaderboard.Load());
        }
        else if (CurrentState == State.Showcase && timerRunning)
        {
            timerRunning = false;
            showcaseDone = true;
            ui.SetTimer(Time.time - raceStartTime);
            ui.SetBanner("FINISH!");
        }
    }

    void HudUpdate()
    {
        if (car == null) return;
        ui.SetSpeed(car.SpeedKmh, car.maxSpeedKmh);
        if (timerRunning) ui.SetTimer(Time.time - raceStartTime);
    }

    public void StartShowcase()
    {
        StopRoutine();
        routine = StartCoroutine(ShowcaseRoutine());
    }

    IEnumerator ShowcaseRoutine()
    {
        CurrentState = State.Showcase;

        for (int i = 0; i < carPrefabs.Length; i++)
        {
            SpawnCar(i, false);
            AttachCamera();
            car.externalInput = true;
            car.inputLocked = true;
            showcaseDone = false;
            timerRunning = false;

            ui.ShowHud(profile.displayName);
            ui.SetBanner(profile.displayName.ToUpper());
            yield return new WaitForSeconds(2.5f);

            ui.SetBanner("");
            car.inputLocked = false;
            raceStartTime = Time.time;
            timerRunning = true;

            float limit = Time.time + 40f;
            while (!showcaseDone && Time.time < limit) yield return null;

            car.inputLocked = true;
            yield return new WaitForSeconds(2.5f);
        }

        routine = null;
        ShowMenu();
    }

    void ShowcaseUpdate()
    {
        if (GameInput.Back()) { ShowMenu(); return; }
        if (car == null) return;

        HudUpdate();

        if (car.inputLocked)
        {
            car.externalThrottle = 0f;
            car.externalSteer = 0f;
            return;
        }
        Vector3 forward = car.transform.forward;
        float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        float offset = car.transform.position.x - startPoint.position.x;
        float desiredYaw = Mathf.Clamp(-offset * 3f, -15f, 15f);

        car.externalThrottle = 1f;
        car.externalSteer = Mathf.Clamp(Mathf.DeltaAngle(yaw, desiredYaw) / 20f, -1f, 1f);

        if (Vector3.Dot(car.transform.up, Vector3.up) < 0.3f && Time.time - lastFlipTime > 1f)
        {
            car.FlipUpright();
            lastFlipTime = Time.time;
        }
    }

    void SpawnCar(int index, bool preview)
    {
        DestroyCar();

        GameObject prefab = carPrefabs[index];
        CarProfile prefabProfile = prefab.GetComponent<CarProfile>();
        Vector3 position = startPoint.position + Vector3.up * prefabProfile.GroundOffset;

        carObject = Instantiate(prefab, position, startPoint.rotation);
        carObject.name = prefabProfile.displayName;
        car = carObject.GetComponent<RaycastCarController>();
        profile = carObject.GetComponent<CarProfile>();

        if (preview)
        {
            car.enabled = false;
            Rigidbody body = carObject.GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic = true;
            foreach (Collider c in carObject.GetComponentsInChildren<Collider>())
                c.enabled = false;
        }
    }

    void DestroyCar()
    {
        if (carObject != null) Destroy(carObject);
        carObject = null;
        car = null;
        profile = null;
    }

    void AttachCamera()
    {
        if (followCamera == null) return;
        followCamera.target = carObject.transform;
        followCamera.enabled = true;
        followCamera.Snap();
    }

    void StopRoutine()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }
}
