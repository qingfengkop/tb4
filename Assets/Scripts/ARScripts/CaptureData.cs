using UnityEngine;
using System;

[Serializable]
public class CaptureData
{
    public string id;
    public float capturedAt;
    public Vector3 position;
    public Vector3 velocity;
    public string prefabName;

    // “µŒÒ Ù–‘
    public string gender;
    public int age;
    public string personality;
    public int power;

    public override string ToString()
    {
        return $"{prefabName} (id:{id}) gender:{gender} age:{age} personality:{personality} power:{power} pos:{position}";
    }
}