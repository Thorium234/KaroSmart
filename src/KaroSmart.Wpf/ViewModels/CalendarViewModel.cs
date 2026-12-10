using System.Collections.ObjectModel;
using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class CalendarViewModel : ViewModelBase
{
    private string _term = "Term1";
    private string _startDate = "";
    private string _endDate = "";
    private string _eventTitle = "";
    private string _eventDate = "";
    private string _eventCategory = "Event";
    private string _status = "";

    public CalendarViewModel()
    {
        Terms = new ObservableCollection<TermPeriod>();
        Events = new ObservableCollection<CalendarEventItem>();
        LoadCommand = new RelayCommand(_ => Load());
        AddPeriodCommand = new RelayCommand(_ => AddPeriod());
        AddEventCommand = new RelayCommand(_ => AddEvent());
        RolloverCommand = new RelayCommand(_ => Rollover());
        Load();
    }

    public ObservableCollection<TermPeriod> Terms { get; }
    public ObservableCollection<CalendarEventItem> Events { get; }
    public ICommand LoadCommand { get; }
    public ICommand AddPeriodCommand { get; }
    public ICommand AddEventCommand { get; }
    public ICommand RolloverCommand { get; }

    public string Term { get => _term; set => SetField(ref _term, value); }
    public string StartDate { get => _startDate; set => SetField(ref _startDate, value); }
    public string EndDate { get => _endDate; set => SetField(ref _endDate, value); }
    public string EventTitle { get => _eventTitle; set => SetField(ref _eventTitle, value); }
    public string EventDate { get => _eventDate; set => SetField(ref _eventDate, value); }
    public string EventCategory { get => _eventCategory; set => SetField(ref _eventCategory, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public void Load()
    {
        Terms.Clear(); foreach (var t in AppServices.CalendarSvc.Terms()) Terms.Add(t);
        Events.Clear(); foreach (var e in AppServices.CalendarSvc.Events()) Events.Add(e);
        Status = $"{Terms.Count} term periods, {Events.Count} events.";
    }

    private void AddPeriod()
    {
        try
        {
            var term = Enum.Parse<AcademicTerm>(Term, true);
            var start = DateOnly.Parse(StartDate.Trim());
            var end = DateOnly.Parse(EndDate.Trim());
            var errors = AppServices.CalendarSvc.AddPeriod(term, start, end);
            Status = errors.Count > 0 ? string.Join(" ", errors) : "Term period saved.";
            Load();
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void AddEvent()
    {
        try
        {
            var date = DateOnly.Parse(EventDate.Trim());
            var category = Enum.TryParse<CalendarCategory>(EventCategory, true, out var c) ? c : CalendarCategory.Event;
            AppServices.CalendarSvc.AddEvent(EventTitle.Trim(), date, category, "");
            Load(); Status = "Event added.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Rollover()
    {
        try { Status = AppServices.CalendarSvc.Rollover(); Load(); }
        catch (Exception ex) { Status = ex.Message; }
    }
}
