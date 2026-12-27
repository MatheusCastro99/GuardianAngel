using GuardianAngel.Core.Collections;
using GuardianAngel.Core.Models.TaskList;
using GuardianAngel.Tests.Infrastructure;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace GuardianAngel.Tests.Services
{
    //The Checklist applies its refresh as single-item changes matched by Id (ADR-007), so the list keeps its scroll position (#241)
    public class KeyedListUpdateTests
    {
        private readonly TaskModel _bottle = TestData.Task("Bottles", priority: 3);
        private readonly TaskModel _crib = TestData.Task("Buy crib", priority: 2);
        private readonly TaskModel _diapers = TestData.Task("Diapers", priority: 1);

        [Fact]
        public void UpdateByKey_NewEntry_IsInsertedAtItsPlace()
        {
            var (shown, changes) = Watch(_bottle, _diapers);

            Apply(shown, _bottle, _crib, _diapers);

            Assert.Equal([_bottle, _crib, _diapers], shown);
            NotifyCollectionChangedEventArgs change = Assert.Single(changes);
            Assert.Equal(NotifyCollectionChangedAction.Add, change.Action);
            Assert.Equal(1, change.NewStartingIndex);
        }

        [Fact]
        public void UpdateByKey_MissingEntry_IsRemoved()
        {
            var (shown, changes) = Watch(_bottle, _crib, _diapers);

            Apply(shown, _bottle, _diapers);

            Assert.Equal([_bottle, _diapers], shown);
            NotifyCollectionChangedEventArgs change = Assert.Single(changes);
            Assert.Equal(NotifyCollectionChangedAction.Remove, change.Action);
            Assert.Equal(1, change.OldStartingIndex);
        }

        [Fact]
        public void UpdateByKey_NewOrder_MovesEntries()
        {
            var (shown, changes) = Watch(_bottle, _crib, _diapers);

            Apply(shown, _diapers, _bottle, _crib);

            Assert.Equal([_diapers, _bottle, _crib], shown);
            NotifyCollectionChangedEventArgs change = Assert.Single(changes);
            Assert.Equal(NotifyCollectionChangedAction.Move, change.Action);
            Assert.Equal(2, change.OldStartingIndex);
            Assert.Equal(0, change.NewStartingIndex);
        }

        [Fact]
        public void UpdateByKey_SameIdNewInstance_ReplacesTheEntry()
        {
            var edited = new TaskModel(2, "Buy bassinet", "Fits next to the bed") { Id = _crib.Id };
            var (shown, changes) = Watch(_bottle, _crib, _diapers);

            Apply(shown, _bottle, edited, _diapers);

            Assert.Same(edited, shown[1]);
            NotifyCollectionChangedEventArgs change = Assert.Single(changes);
            Assert.Equal(NotifyCollectionChangedAction.Replace, change.Action);
        }

        [Fact]
        public void UpdateByKey_TaskTurnedAppointment_ReplacesTheEntryAndMovesIt()
        {
            var converted = new AppointmentModel("Riverside Clinic", DateTime.Today.AddDays(7), new TimeSpan(9, 30, 0), new TimeSpan(10, 15, 0), 4, "Buy crib", "") { Id = _crib.Id };
            var (shown, changes) = Watch(_bottle, _crib, _diapers);

            Apply(shown, converted, _bottle, _diapers);

            Assert.Same(converted, shown[0]);
            Assert.Equal(3, shown.Count);
            Assert.Equal(
                [NotifyCollectionChangedAction.Move, NotifyCollectionChangedAction.Replace],
                changes.Select(change => change.Action));
        }

        [Fact]
        public void UpdateByKey_UnchangedList_RaisesNothing()
        {
            var (shown, changes) = Watch(_bottle, _crib, _diapers);

            Apply(shown, _bottle, _crib, _diapers);

            Assert.Empty(changes);
        }

        [Fact]
        public void UpdateByKey_EverythingDifferent_NeverResets()
        {
            var (shown, changes) = Watch(_bottle, _crib);

            Apply(shown, _diapers);
            Apply(shown);
            Apply(shown, _crib, _bottle, _diapers);

            Assert.Equal([_crib, _bottle, _diapers], shown);
            Assert.DoesNotContain(changes, change => change.Action == NotifyCollectionChangedAction.Reset);
        }

        private static (ObservableCollection<TaskModel> Shown, List<NotifyCollectionChangedEventArgs> Changes) Watch(params TaskModel[] tasks)
        {
            var shown = new ObservableCollection<TaskModel>(tasks);
            var changes = new List<NotifyCollectionChangedEventArgs>();
            shown.CollectionChanged += (_, e) => changes.Add(e);

            return (shown, changes);
        }

        private static void Apply(ObservableCollection<TaskModel> shown, params TaskModel[] wanted) =>
            shown.UpdateByKey(wanted, task => task.Id);
    }
}
