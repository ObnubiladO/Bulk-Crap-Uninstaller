using System;
using System.IO;
using BulkCrapUninstaller.Functions.Ratings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class UninstallerRatingManagerTests
    {
        private readonly UninstallerRatingManager _manager = new();

        [TestMethod]
        public void EmptyUntilRated()
        {
            Assert.IsFalse(_manager.GetRating("Test").HasValue);
            _manager.SetMyRating("Test", UninstallerRating.Bad);
            Assert.AreEqual((int)UninstallerRating.Bad, _manager.GetRating("Test").MyRating);
            Assert.IsFalse(_manager.GetRating("Other").HasValue);
        }

        [TestMethod]
        public void RejectsInvalidRatings()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => _manager.SetMyRating(null, UninstallerRating.Good));
            Assert.ThrowsExactly<ArgumentException>(() => _manager.SetMyRating("Test", UninstallerRating.Unknown));
        }

        [TestMethod]
        public void UpdatingReplacesRating()
        {
            _manager.SetMyRating("Test", UninstallerRating.Bad);
            _manager.SetMyRating("Test", UninstallerRating.Good);
            Assert.AreEqual(1, _manager.UserRatingCount);
            Assert.AreEqual((int)UninstallerRating.Good, _manager.GetRating("Test").MyRating);
        }

        [TestMethod]
        public void RoundTripAndDeleteLocalRatings()
        {
            var dir = Directory.CreateTempSubdirectory("BCUDarkRatings");
            try
            {
                _manager.SetMyRating("Test", UninstallerRating.Good);
                _manager.SerializeCache(dir);
                _manager.ClearRatings();
                _manager.DeserializeCache(dir);
                Assert.AreEqual((int)UninstallerRating.Good, _manager.GetRating("Test").MyRating);
                UninstallerRatingManager.DeleteCache(dir);
                _manager.ClearRatings();
                _manager.DeserializeCache(dir);
                Assert.AreEqual(0, _manager.UserRatingCount);
            }
            finally
            {
                dir.Delete(true);
            }
        }
    }
}