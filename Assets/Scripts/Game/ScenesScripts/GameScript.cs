using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class GameScript : MonoBehaviour
{
    public class Cell
    {
        public Cell(int _width, int _height)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = new string("cell_" + _width + "_" + _height);
        }

        public GameObject go;
        public BuildingDto building;
    }


    private float cameraSize = 0f;
    private float cameraRatio = 0f;
    private List<List<Cell>> cells = new List<List<Cell>>();


    private void Awake()
    {
        if (Camera.main.orthographic)
        {
            cameraSize = Camera.main.orthographicSize;
            cameraRatio = Camera.main.aspect;
        }
        else
        {
            cameraSize = 5f;
        }

        CreateUI();
        CreateVillage();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    void CreateUI()
    {
        // BackGround
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.transform.localScale = new Vector3(1f * cameraRatio, 1f, 1f);
        plane.transform.localPosition = new Vector3(0f, 0f, 0f);
        plane.transform.Rotate(new Vector3(-90, 0, 0));
        plane.GetComponent<Renderer>().material.color = ColorManager.Instance.GetColor("P_LightGreen");

        // UpperBar
        plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.transform.localScale = new Vector3(1f * cameraRatio, 1f, 1f / 5f);
        plane.transform.localPosition = new Vector3(0f, 4f, -1f);
        plane.transform.Rotate(new Vector3(-90, 0, 0));
        MeshRenderer rd = plane.GetComponent<MeshRenderer>();
        rd.material.color = ColorManager.Instance.GetColor("P_DarkGreen");
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Village

    }

    void CreateVillage()
    {
        Vector2 villageStart    = new Vector2(-5f, 1.5f);
        Vector2 rightRotation   = new Vector3(-90, 0, 0);
        Vector2 rightScale      = new Vector3(1f / 20f, 1f, 1f / 20f);
        float halfCellSize      = 0.5f;

        //Transform daddy = new GameObject("DaddyCells").transform;
        //daddy.position = villageStart;

        for (int i = 0; i < 10; i++)
        {
            List<Cell> cellsTemp = new List<Cell>();
            for (int j = 0; j < 15; j++)
            {
                Cell cellTemp = new Cell(i, j);
                cellTemp.go.transform.position = new Vector3(villageStart.x + (j * halfCellSize), villageStart.y - (i * halfCellSize), -1);
                cellTemp.go.transform.localScale = rightScale;
                cellTemp.go.transform.Rotate(rightRotation);
                //cellTemp.go.transform.SetParent(daddy);
                MeshRenderer rd = cellTemp.go.GetComponent<MeshRenderer>();
                rd.material.color = ColorManager.Instance.GetColor("P_Green");
                rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cellsTemp.Add(cellTemp);
            }
            cells.Add(cellsTemp);
        }

        foreach (var building in StatsManager.Instance.GetBuildings())
        {
            cells[(int)building.Position.x][(int)building.Position.y].building = building;
        }
    }
}
