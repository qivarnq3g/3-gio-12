using UnityEngine;
namespace BaGio12.Story
{
    public sealed class NightBagPresentation : MonoBehaviour
    {
        public NightOneDirector director;
        public Transform flap;
        public GameObject closedModel, openModel;
        void LateUpdate()
        {
            bool open = director.State.bagOpen;
            if (closedModel != null && openModel != null && openModel.activeSelf != open) { openModel.SetActive(open); closedModel.SetActive(!open); }
            if (flap != null) flap.localRotation = Quaternion.Euler(open ? -28 : 0, 0, 0);
        }
    }
}
