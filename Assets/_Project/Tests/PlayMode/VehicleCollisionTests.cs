using System.Collections;
using NUnit.Framework;
using Riddler.Core;
using Riddler.Missions;
using Riddler.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Riddler.Tests
{
    /// <summary>Every traffic vehicle is solid, and the finale's motorbike cannot ride through one.</summary>
    public class VehicleCollisionTests
    {
        [UnitySetUp] public IEnumerator FreshRun() { GameManager.Instance.StartNewRun(); yield return null; }

        [UnityTest]
        public IEnumerator VehiclesAreSolid_AndTheBikeCannotRideThroughThem()
        {
            while (GameManager.Instance.IsLoading) yield return null;
            SceneManager.LoadScene(SceneIds.Finale);
            yield return new WaitForSeconds(1f);

            var vehicles = Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
            Assert.Greater(vehicles.Length, 0, "no traffic in the finale");
            foreach (var v in vehicles)
            {
                var box = v.GetComponent<BoxCollider>();
                Assert.IsNotNull(box, v.name + " has no collider");
                Assert.IsFalse(box.isTrigger, v.name + " collider is a trigger");
                var rb = v.GetComponent<Rigidbody>();
                Assert.IsNotNull(rb, v.name + " has no rigidbody");
                Assert.IsTrue(rb.isKinematic, v.name + " rigidbody should be kinematic");
            }

            // park one car across the centre line, 12 m in front of the bike, and ride straight at it
            var bike = Object.FindAnyObjectByType<Bike>();
            var car = vehicles[0];
            // (the traffic manager ticks agents directly, so park it through its own settings: no speed, on the centre line)
            car.cruise = 0f; car.laneZ = bike.transform.position.z; car.wrap = 1000f;
            car.transform.SetPositionAndRotation(bike.transform.position + bike.transform.forward * 12f, Quaternion.Euler(0, 0, 0));
            yield return new WaitForSeconds(1.5f);   // let it brake to a stop
            Physics.SyncTransforms();
            float carX = car.transform.position.x;
            Assert.Less(Mathf.Abs(car.transform.position.z - bike.transform.position.z), 0.5f, "car did not park in the bike's path");
            bike.autopilot = true; bike.controllable = true;
            yield return new WaitForSeconds(4f);
            float bikeX = bike.transform.position.x;   // the bike rides toward -x
            Assert.Greater(bikeX, carX, $"the bike rode through the car (bike x {bikeX:0.0}, car x {carX:0.0})");
        }
    }
}
