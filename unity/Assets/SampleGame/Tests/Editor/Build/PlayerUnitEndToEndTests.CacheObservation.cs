#nullable enable

using System;
using System.IO;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace SampleGame.Tests.Editor.Build
{
    public sealed partial class PlayerUnitEndToEndTests
    {
        private sealed class Reservation
        {
            internal Reservation(string recordPath, ContentReservationRecord record)
            {
                RecordPath = recordPath;
                StagingPath = recordPath.Substring(0, recordPath.Length - ContentStagingReservation.RecordSuffix.Length);
                Id = Path.GetFileName(StagingPath);
                LockPath = StagingPath + ContentStagingReservation.LockSuffix;
                RecordHash = Hash(recordPath);
                Bytes = record.bytes;
                Intent = record.intent;
            }

            internal string Id { get; }
            internal string RecordPath { get; }
            internal string StagingPath { get; }
            internal string LockPath { get; }
            internal string RecordHash { get; }
            internal long Bytes { get; }
            internal string Intent { get; }
        }

        private static Reservation? FindReservation(Preparation input, string identity)
        {
            var staging = Path.Combine(input.cache, "staging");
            if (!Directory.Exists(staging)) return null;
            return Directory.EnumerateFiles(staging, "*" + ContentStagingReservation.RecordSuffix).Select(path =>
            {
                var id = Path.GetFileName(path).Substring(0, Path.GetFileName(path).Length - ContentStagingReservation.RecordSuffix.Length);
                if (!ContentStagingReservation.IsGuid(id)) return null;
                try
                {
                    var record = JsonUtility.FromJson<ContentReservationRecord>(File.ReadAllText(path));
                    if (!record.Valid || !record.IsTransfer || record.contentSet != Set ||
                        record.revision != identity || record.target != Target) return null;
                    var reservation = new Reservation(path, record);
                    return Directory.Exists(reservation.StagingPath) &&
                           ContentStagingReservation.Probe(reservation.LockPath) == ContentReservationLiveness.Live
                        ? reservation : null;
                }
                catch (FileNotFoundException) { return null; }
            }).SingleOrDefault(value => value != null);
        }

        private static void SaveReservation(PlayerProcessRun run, string stage, Reservation reservation)
        {
            var hasRecord = File.Exists(reservation.RecordPath);
            var hasStaging = Directory.Exists(reservation.StagingPath);
            var lockDirectory = Path.GetDirectoryName(reservation.LockPath)!;
            var hasLock = Directory.Exists(lockDirectory) &&
                Directory.EnumerateFileSystemEntries(lockDirectory).Contains(reservation.LockPath, StringComparer.OrdinalIgnoreCase);
            var liveness = ContentStagingReservation.Probe(reservation.LockPath);
            File.WriteAllText(Path.Combine(run.CaseDirectory, stage + ".txt"),
                $"{Now()} pid={run.Process.Id} reservation={reservation.Id} bytes={reservation.Bytes} intent={reservation.Intent} " +
                $"record={hasRecord} hash={(hasRecord ? Hash(reservation.RecordPath) : "-")} " +
                $"staging={hasStaging} lock={hasLock} liveness={liveness}");
            if (hasRecord) File.Copy(reservation.RecordPath, Path.Combine(run.CaseDirectory, stage + ".reservation.json"));
            if (hasStaging)
                File.WriteAllLines(Path.Combine(run.CaseDirectory, stage + "-staging.txt"),
                    Directory.EnumerateFiles(reservation.StagingPath, "*", SearchOption.AllDirectories)
                        .Select(path => Path.GetRelativePath(reservation.StagingPath, path) + " " + new FileInfo(path).Length));
        }

    }
}
