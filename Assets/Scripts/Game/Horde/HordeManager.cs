using UnityEngine;
using UnityEngine.InputSystem;

public class HordeManager : MonoBehaviour
{
    [SerializeField] int nbOfEnnemies = 1;
    [SerializeField] Vector3 position;
    [SerializeField] GameObject ennemies;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartWave();
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.pKey.wasReleasedThisFrame)
        {
            StartWave();
        }
    }

    public void StartWave()
    {
        position = GetRandomPos();
        for (int i = 0; i < nbOfEnnemies; i++)
        {
            Instantiate(ennemies, position, transform.rotation, transform);
        }
    }

    Vector3 GetRandomPos()
    {
        Vector3 randPos = new Vector3(21, 0, 21);

        switch (Random.Range(1, 5))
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
