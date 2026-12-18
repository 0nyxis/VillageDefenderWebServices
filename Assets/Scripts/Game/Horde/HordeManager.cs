using UnityEngine;
using UnityEngine.InputSystem;

public class HordeManager : MonoBehaviour
{
    [Header("Horde Info")]
    [SerializeField] int nbOfEnnemies = 1;
    [SerializeField] float waveDuration = 10.0f;

    [Header("Links to other item")]
    [SerializeField] GameObject ennemies;
    [SerializeField] GameObject btnStart;

    Vector3 position;
    public GameScript gameScript;

    public bool hasEndWaveProcessed;

    float currentTimerWave;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //StartWave();
        hasEndWaveProcessed = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.pKey.wasReleasedThisFrame)
        {
            StartWave();
        }

        if (Keyboard.current.kKey.wasReleasedThisFrame)
        {
            EndWave();
        }

        if (!IsWaveOver())
        {
            if (currentTimerWave <= 0)
            {
                EndWave();
                Debug.Log(hasEndWaveProcessed);

            }
            else
            {
                currentTimerWave -= Time.deltaTime;
            }
        }
    }

    public void StartWave()
    {
        btnStart.SetActive(false);

        int randDir = Random.Range(1, 5);

        position = GetRandomPos(randDir);
        for (int i = 0; i < nbOfEnnemies; i++)
        {
            Vector3 pos = position + GetSmallOffset(randDir);
            pos.x = Mathf.Clamp(pos.x, 21, 61);
            pos.z = Mathf.Clamp(pos.z, 21, 61);

            GameObject enn = Instantiate(ennemies, pos, transform.rotation, transform);
            enn.GetComponent<Ennemy>().gameScript = gameScript;
        }
        currentTimerWave = waveDuration;
    }

    public void EndWave()
    {
        currentTimerWave = 0;
        for (int child = 0; child < transform.childCount; child++)
        {
            Destroy(transform.GetChild(child).gameObject);
        }
        btnStart.SetActive(true);

        hasEndWaveProcessed = false;
    }

    public bool IsWaveOver()
    {
        return !(transform.childCount > 0);
    }

    Vector3 GetSmallOffset(int dir)
    {
        switch (dir)
        {
            // North Offset
            case 1:
                return new Vector3(Random.Range(-6, 6), 0, 0);
            // East Offset
            case 2:
                return new Vector3(0, 0, Random.Range(-6, 6));
            // South Offset
            case 3:
                return new Vector3(Random.Range(-6, 6), 0, 0);
            // West Offset
            case 4:
                return new Vector3(0, 0, Random.Range(-6, 6));
            default:
                return Vector3.zero;
        }
    }

    Vector3 GetRandomPos(int direction)
    {
        Vector3 randPos = new Vector3(21, 0, 21);

        switch (direction)
        {
            // Spawning North
            case 1:
                randPos += new Vector3(Random.Range(0, 41), 0, 40);
                break;
            // Spawning East
            case 2:
                randPos += new Vector3(40, 0, Random.Range(0, 41));
                break;
            // Spawning South
            case 3:
                randPos += new Vector3(Random.Range(0, 41), 0, 0);
                break;
            // Spawning West
            case 4:
                randPos += new Vector3(0, 0, Random.Range(0, 41));
                break;
        }

        return randPos;
    }
}
