using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [CreateAssetMenu(menuName="Naghsh/Optical Material",fileName="OpticalMaterial")]
    public sealed class OpticalMaterialAsset:ScriptableObject
    {
        [SerializeField]private string materialId;[SerializeField]private OpticalMaterialKind kind;
        [SerializeField]private Vector3 transmission=Vector3.one;[SerializeField,Range(0,1)]private float attenuation=1,reflectivity=1;[SerializeField]private bool twoSided=true;
        public OpticalMaterialDefinition Snapshot()=>new OpticalMaterialDefinition(materialId,kind,AuthoredOptics.RGB(transmission),attenuation,reflectivity,twoSided);
    }
}
