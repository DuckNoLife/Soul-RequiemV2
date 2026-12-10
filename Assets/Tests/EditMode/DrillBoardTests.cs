using NUnit.Framework;
using SoulRequiem.Gameplay;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// DrillBoard is static HUD data shared by the Drill Yard, Registrar, Absalom and Vessel fights. Because statics survive scene loads,
    /// leaving a fight mid-way once left the Vessel board ("PHASE 5/5 LAST GRASP") on screen in Map 1 after New Game.
    /// Clear() runs on every scene load; these tests pin that it hides the board and wipes the text a fight wrote.
    /// </summary>
    public class DrillBoardTests
    {
        [Test]
        public void Clear_hides_the_board_and_forgets_the_last_fight()
        {
            DrillBoard.Begin(5, "LAST GRASP", 2);
            DrillBoard.Objective = "Survive its last grasp.";
            DrillBoard.StationLabel = "PHASE"; DrillBoard.ShoutName = "VESSEL";
            DrillBoard.Finish("BROKEN", UnityEngine.Color.white);

            DrillBoard.Clear();

            Assert.IsFalse(DrillBoard.Active);
            Assert.AreEqual("", DrillBoard.Title);
            Assert.AreEqual("", DrillBoard.Objective);
            Assert.AreEqual("", DrillBoard.Result);
            Assert.AreEqual("STN", DrillBoard.StationLabel);
            Assert.AreEqual("BURLAP", DrillBoard.ShoutName);
        }

        [Test]
        public void Begin_after_Clear_shows_the_board_again()
        {
            DrillBoard.Clear();
            DrillBoard.Begin(1, "BLADE DRILL", 3);
            Assert.IsTrue(DrillBoard.Active);
            Assert.AreEqual("BLADE DRILL", DrillBoard.Title);
            DrillBoard.Clear();
        }
    }
}
