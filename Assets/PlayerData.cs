using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlayerData 
{
    public int level;
    public int health;
    public float[] position;
    public bool[] lessonPassed;
    public bool unit1BossPassed;    

    public PlayerData (Player player) {
        level = player.level;
        health = player.health;

        position = new float[3];
        position[0] = player.transform.position.x;
        position[1] = player.transform.position.y;
        position[2] = player.transform.position.z;
        lessonPassed = (bool[])player.lessonPassed.Clone();
        unit1BossPassed = player.unit1BossPassed;

    }
}
