using Interactables.Interobjects;
using MapGeneration;
using UnityEngine;

namespace FacilityNavigation
{
    /// <summary>A reachable point inside a neighbouring room, just past the shared doorway/connector.</summary>
    public readonly struct RoomEntry
    {
        public RoomEntry(RoomIdentifier room, Vector3 position)
        {
            Room = room;
            Position = position;
        }

        public RoomIdentifier Room { get; }
        public Vector3 Position { get; }
    }

    /// <summary>
    /// An elevator crossing on a bot's current path, from the landing in front of one door to the
    /// landing in front of the other.
    /// </summary>
    public readonly struct ElevatorLinkSegment
    {
        public ElevatorLinkSegment(Vector3 origin, Vector3 destination, ElevatorDoor originDoor, ElevatorDoor destinationDoor)
        {
            Origin = origin;
            Destination = destination;
            OriginDoor = originDoor;
            DestinationDoor = destinationDoor;
        }

        public Vector3 Origin { get; }
        public Vector3 Destination { get; }
        public ElevatorDoor OriginDoor { get; }
        public ElevatorDoor DestinationDoor { get; }
        public bool HasDoors => OriginDoor != null && DestinationDoor != null;
    }
}
