using System.Collections.Generic;
using UnityEngine;
using UnloadingArea;

public class ListNecessarySupplies : MonoBehaviour
{
    [SerializeField] private List<UnloadRequirement> _requirements = new();

    public List<UnloadRequirement> Requirements => _requirements;
}