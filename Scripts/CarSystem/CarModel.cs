namespace Controller
{
    [System.Serializable]
    public class CarModel
    {
        public bool Controllable = true;
        public float HorizontalInput;
        public float VerticalInput;
        public bool HandBrakeActive = false;
        public float CurrenSteeringAngle = 0f;
        public float TurnSmoothness = 5f;
    }
}