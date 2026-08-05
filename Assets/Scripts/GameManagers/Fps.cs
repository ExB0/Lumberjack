using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameManagers
{
    public class Fps : MonoBehaviour
    {
        private const int TargetFrameRate = 60;
        
        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
