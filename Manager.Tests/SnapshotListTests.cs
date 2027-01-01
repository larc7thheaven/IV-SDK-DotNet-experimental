using System.Collections.Generic;
using Manager.Classes;
using Xunit;

namespace Manager.Tests
{
    public class SnapshotListTests
    {
        private static SnapshotList<string> OpenList(params string[] items)
        {
            SnapshotList<string> list = new SnapshotList<string>();
            list.Open();
            foreach (string item in items)
                Assert.True(list.Add(item));
            return list;
        }

        [Fact]
        public void Add_RefusesDuplicatesAndAClosedList()
        {
            SnapshotList<string> list = new SnapshotList<string>();
            Assert.False(list.Add("a"));

            list.Open();
            Assert.True(list.Add("a"));
            Assert.False(list.Add("a"));
            Assert.Equal(new[] { "a" }, list.Snapshot);
        }

        [Fact]
        public void Snapshot_DoesNotChangeWhileItIsIterated()
        {
            SnapshotList<string> list = OpenList("a", "b", "c");
            List<string> seen = new List<string>();

            foreach (string item in list.Snapshot)
            {
                seen.Add(item);
                list.Remove("b");
                list.Add(item + "2");
            }

            Assert.Equal(new[] { "a", "b", "c" }, seen);
            Assert.Equal(new[] { "a", "c", "a2", "b2", "c2" }, list.Snapshot);
        }

        [Fact]
        public void RemoveWhere_ReturnsTheCount_AndReportsEachItem()
        {
            List<string> removed = new List<string>();
            SnapshotList<string> list = new SnapshotList<string>(removed.Add);
            list.Open();
            list.Add("a1");
            list.Add("b");
            list.Add("a2");

            Assert.Equal(2, list.RemoveWhere(x => x[0] == 'a'));
            Assert.Equal(new[] { "a1", "a2" }, removed);
            Assert.False(list.Remove("a1"));
            Assert.Equal(new[] { "b" }, list.Snapshot);
        }

        [Fact]
        public void Close_RemovesEverythingAndRefusesNewItems()
        {
            SnapshotList<string> list = OpenList("a", "b");

            list.Close();

            Assert.Empty(list.Snapshot);
            Assert.False(list.Add("c"));
        }
    }
}
