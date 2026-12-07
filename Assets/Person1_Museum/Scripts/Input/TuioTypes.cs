using System;

namespace GameMuseum.Person1.Input
{
    [Serializable]
    public struct TuioObjectData
    {
        public int sessionId;
        public int symbolId;
        public float x;
        public float y;
        public float angleRadians;
        public float xSpeed;
        public float ySpeed;
        public float rotationSpeed;
        public long lastUpdatedFrame;
    }

    [Serializable]
    public struct TuioCursorData
    {
        public int sessionId;
        public float x;
        public float y;
        public float xSpeed;
        public float ySpeed;
    }
}
