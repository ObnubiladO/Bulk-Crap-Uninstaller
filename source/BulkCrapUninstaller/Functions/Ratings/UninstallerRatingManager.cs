/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BulkCrapUninstaller.Functions.Ratings
{
    public partial class UninstallerRatingManager
    {
        private const string FileName = "BCUDark.Ratings.json";
        private readonly Dictionary<ulong, int> _myRatings = new();

        public int UserRatingCount => _myRatings.Count;

        public void SetMyRating(string appKey, UninstallerRating rating)
        {
            if (string.IsNullOrEmpty(appKey))
                throw new ArgumentNullException(nameof(appKey));
            if (rating == UninstallerRating.Unknown)
                throw new ArgumentException("Can't set unknown rating", nameof(rating));

            _myRatings[Utils.StableHash(appKey)] = (int)rating;
        }

        public RatingEntry GetRating(string appName) => new()
        {
            ApplicationName = appName,
            MyRating = _myRatings.TryGetValue(Utils.StableHash(appName), out var value) ? value : null
        };

        public void SerializeCache(DirectoryInfo directory)
        {
            var path = Path.Combine(directory.FullName, FileName);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(_myRatings));
            File.Move(path + ".tmp", path, true);
        }

        public static void DeleteCache(DirectoryInfo directory) =>
            File.Delete(Path.Combine(directory.FullName, FileName));

        public void DeserializeCache(DirectoryInfo directory)
        {
            var path = Path.Combine(directory.FullName, FileName);
            if (!File.Exists(path)) return;
            var saved = JsonSerializer.Deserialize<Dictionary<ulong, int>>(File.ReadAllText(path));
            if (saved == null) throw new InvalidDataException();
            _myRatings.Clear();
            foreach (var pair in saved)
                _myRatings.Add(pair.Key, pair.Value);
        }

        public void ClearRatings() => _myRatings.Clear();
    }
}