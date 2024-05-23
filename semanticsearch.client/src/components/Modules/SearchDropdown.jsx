import { useState } from 'react';
import PropTypes from 'prop-types'; // Import PropTypes
import CustomField from '@modules/CustomField';
import MetadataDropdown from '@modules/MetadataDropdown';

const SearchDropdown = ({ enabled, onChange }) => {
    const [searchCriteria, setSearchCriteria] = useState({
        title: '',
        fromDate: '',
        toDate: '',
        textDocOnly: false,
        imageDocOnly: false,
        isNewest: false,
        locations: [],
        businesses: [],
        documentTags: []
    });

    const handleSearchCriteriaChange = (updatedCriteria) => {
        setSearchCriteria(prevState => ({
            ...prevState,
            ...updatedCriteria
        }));
        onChange(updatedCriteria);
    };

    const handleCheckboxChange = (checkboxName, value) => {
        if (checkboxName === 'textDocOnly' && value) {
            handleSearchCriteriaChange({ imageDocOnly: false });
        } else if (checkboxName === 'imageDocOnly' && value) {
            handleSearchCriteriaChange({ textDocOnly: false });
        }
        handleSearchCriteriaChange({ [checkboxName]: value });
    };

    const handleTimeRangeChange = (value) => {
        if (value === '') {
            handleSearchCriteriaChange({ fromDate: '' })
            handleSearchCriteriaChange({ toDate: '' })
        } else {
            const currentTime = new Date().toISOString(); // Get current time in ISO format
            value = parseInt(value);
            const selectedRange = timeRanges.find(range => range.value === value);
            if (selectedRange) {
                const fromDateValue = new Date(Date.now() - value).toISOString(); // Calculate fromDate
                const toDateValue = currentTime; // toDate is current time
                handleSearchCriteriaChange({ fromDate: fromDateValue.slice(0, 19) + 'Z' })
                handleSearchCriteriaChange({ toDate: toDateValue.slice(0, 19) + 'Z' })
            }
        }
    };

    const timeRanges = [
        { label: 'Any', value: '' },
        { label: 'Last hour', value: 3600000 }, // 1 hour in milliseconds
        { label: 'Last 12 hours', value: 43200000 }, // 12 hours in milliseconds
        { label: 'Last 24 hours', value: 86400000 }, // 24 hours in milliseconds
        { label: 'Last week', value: 604800000 }, // 7 days in milliseconds
        { label: 'Last month', value: 2592000000 }, // 30 days in milliseconds (approx)
        { label: 'Last year', value: 31536000000 } // 365 days in milliseconds (approx)
    ];

    return enabled ? (
        <div className="metacard">
            <h4>Tools</h4>
            <CustomField label="Document Title:" type="input" value={searchCriteria.title} onChange={(value) => handleSearchCriteriaChange({ title: value !== '' ? value : '' })} />
            <div
                style={{ backgroundColor: searchCriteria.fromDate ? 'rgba(0, 0, 255, 0.2)' : 'transparent', padding: '5px', borderRadius: '5px', width: '100%', display: 'flex' }}
            >
                <label style={{ textTransform: 'capitalize', marginRight: '5px', flex: '0', textWrap: 'nowrap' }} htmlFor="timeRangeSelect">Select Time Range:</label>
                <select id="timeRangeSelect" style={{ flex: '2', marginRight: '1px', width: '100%', height: '25px' }} onChange={(e) => handleTimeRangeChange(e.target.value)}>
                    {timeRanges.map((range, index) => (
                        <option key={index} value={range.value}>{range.label}</option>
                    ))}
                </select>
            </div>
            <CustomField label="Text Only" type="checkbox" value={searchCriteria.textDocOnly} onChange={(value) => handleCheckboxChange('textDocOnly', value)} />
            <CustomField label="Image Only" type="checkbox" value={searchCriteria.imageDocOnly} onChange={(value) => handleCheckboxChange('imageDocOnly', value)} />
            <CustomField label="Newest Only" type="checkbox" value={searchCriteria.isNewest} onChange={(value) => handleSearchCriteriaChange({isNewest: value })} />
            <MetadataDropdown label="location" onChange={(value) => handleSearchCriteriaChange({ locations: value })} />
            <MetadataDropdown label="business" onChange={(value) => handleSearchCriteriaChange({ businesses: value })} />
            <MetadataDropdown label="documentTag" onChange={(value) => handleSearchCriteriaChange({ documentTags: value })} />
        </div>
    ) : null;
};

// Add PropTypes validation
SearchDropdown.propTypes = {
    enabled: PropTypes.bool.isRequired, // Prop validation for enabled, required boolean
    onChange: PropTypes.func.isRequired, // Prop validation for onChange, required function
};

export default SearchDropdown;
