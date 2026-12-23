using UnityEngine;
namespace Codebreaker
{
    public sealed class ModeledOffice : MonoBehaviour
    {
        public Camera view;
        public Transform[] bays, outlets, storage;
        public ModeledComputer[] computers;
        public Transform fanRotor, hourHand, minuteHand, secondHand, reelA, reelB, printerPaper;
        public Light deskLight;
        public LineRenderer[] bayGuides;
        public MeshRenderer[] outletLamps;
        public Transform fanHead;
        public Light taskLight;
        public Transform analystBookCover;
        public OfficeInteractable[] interactions;
        public Vector3 Seat => new Vector3(0,1.72f,-2.65f);
        public Quaternion SeatRotation(float yaw) => Quaternion.Euler(5,yaw,0);
        public OfficeInteractable Find(OfficeAction action,int index=0)
        {
            foreach(var target in interactions) if(target != null && target.action==action && target.index==index) return target;
            return null;
        }
    }
}
