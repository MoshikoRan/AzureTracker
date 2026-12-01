using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace AzureTracker
{
    public delegate void FilterChanged(Type t, string tag, string text);
    public class AzureObjectListViewModel : ViewModelBase
    {
        public FilterChanged? OnFilterChanged = null;
        public const string INIT_VIEW = "InitView";
        public const string CLEAR_FILTER = "ClearFilter";
        public const string REFRESH_VIEW = "RefreshView";

        public IEnumerable<AzureObjectBase>? SelectedAzureObjectBase { get; set; }
        IEnumerable<AzureObjectBase>? m_lstAzureObjectsBase;
        public IEnumerable<AzureObjectBase>? AzureObjectsBase
        {
            get { return m_lstAzureObjectsBase; }
            set
            {
                if (m_lstAzureObjectsBase != value)
                {
                    m_lstAzureObjectsBase = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(AzureObjectsCountStr));
                }
            }
        }

        public int AzureObjectsCount { get { return m_lstAzureObjectsBase == null ? 0 : m_lstAzureObjectsBase.Count(); } }
        public string AzureObjectsCountStr
        {
            get 
            { 
                var count = AzureObjectsCount;
                return $"{count} items";
            }
        }

        Dictionary<string, string> m_dicFilter = new Dictionary<string, string>();
        internal void ResetFilter(Dictionary<string, string> filter)
        {
            m_dicFilter = filter;
        }

        IEnumerable<AzureObjectBase>? m_data = null;

        public void SetData(IEnumerable<AzureObjectBase> data)
        {
            m_data = data;
            FilterData();
            InitView();
        }
        private void FilterData()
        {
            IEnumerable<AzureObjectBase>? filteredData = m_data;
            if ((filteredData != null) && (m_dicFilter != null))
            {
                foreach (var key in m_dicFilter.Keys)
                {
                    string[] or_values = m_dicFilter[key].Split(';', StringSplitOptions.RemoveEmptyEntries);

                    foreach (var item in or_values)
                    {
                        string[] and_values = m_dicFilter[key].Split('&', StringSplitOptions.RemoveEmptyEntries);

                        if (and_values.Length > 0 && filteredData.Count() > 0)
                        {
                            PropertyInfo? pi = filteredData.First().GetType().GetProperty(key);
                            if (pi != null)
                            {
                                filteredData = filteredData.Where(
                                    predicate: p => ApplyFilter(p, pi, and_values));
                            }
                        }
                    }
                }
                if (filteredData.Count() == 0)
                    filteredData = m_data;
            }
            AzureObjectsBase = filteredData;
        }

        private bool ApplyFilter(AzureObjectBase aob, PropertyInfo? pi, string[] values)
        {
            int condition_count = 0;
            foreach (string val in values)
            {
                if (!string.IsNullOrWhiteSpace(val))
                {
                    var sVal = pi?.GetValue(aob)?.ToString();
                    if (!string.IsNullOrEmpty(sVal))
                    {
                        if (val.Contains("!"))
                        {
                            var val2 = val.Replace("!", string.Empty);
                            if (!sVal.Contains(val2, StringComparison.OrdinalIgnoreCase))
                            {
                                condition_count++;
                            }
                        }
                        else
                        {
                            if (sVal.Contains(val, StringComparison.OrdinalIgnoreCase))
                            {
                                condition_count++;
                            }
                        }
                    }
                }
            }

            return (condition_count == values.Length);
        }

        internal void SetFilter(string tag, string text)
        {
            if (m_data?.Count() > 0)
            {
                m_dicFilter[tag] = text;
                FilterData();
                OnFilterChanged?.Invoke(m_data.First().GetType(), tag, text);
            }
        }

        internal string GetFilter(string tag)
        {
            if (m_dicFilter.ContainsKey(tag))
            {
                return m_dicFilter[tag];
            }
            return string.Empty;
        }

        internal void InitView()
        {
            OnPropertyChanged(INIT_VIEW);
        }

        internal void ClearFilter()
        {
            if (m_dicFilter.Count > 0)
            {
                m_dicFilter.Clear();
                FilterData();
                OnPropertyChanged(CLEAR_FILTER);
            }
        }

        internal void RefreshView()
        {
            FilterData();
            OnPropertyChanged(REFRESH_VIEW);
        }
    }
}
