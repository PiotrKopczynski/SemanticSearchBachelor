import { useState, useEffect, useCallback } from 'react';
import PropTypes from 'prop-types';
import { getLabels, getTags } from '@api';
import { useMsal } from "@azure/msal-react";

const PropertySelection = ({ onChange }) => {
    const [labels, setLabels] = useState([]);
    const [selectedLabel, setSelectedLabel] = useState('');
    const [tagValues, setTagValues] = useState([]);
    const [selectedTagValue, setSelectedTagValue] = useState('');
    const { accounts, instance } = useMsal();

    const fetchLabels = useCallback(async () => {
        try {
            const labelsData = await getLabels(accounts, instance);
            setLabels(labelsData);
        } catch (error) {
            console.error('Error fetching labels:', error);
        }
    }, [accounts, instance]);

    useEffect(() => {
        fetchLabels();
    }, [fetchLabels]);

    const handleLabelChange = async (label) => {
        setSelectedLabel(label);
        try {
            if (label) {
                const tagValuesData = await getTags(accounts, instance, label);
                setTagValues(tagValuesData);
            }
        } catch (error) {
            console.error(`Error fetching tag values for label "${label}":`, error);
        }
    };

    const handleTagValueChange = (id, name) => {
        console.log("Selected tag id:", id);
        console.log("Selected tag name:", name);
        setSelectedTagValue(id);
        onChange(selectedLabel, id); // Pass ID instead of name
    };

    return (
        <div>
            <div>
                <label>Select Label:</label>
                <select value={selectedLabel} onChange={(e) => handleLabelChange(e.target.value)}>
                    <option value="">Select Label...</option>
                    {labels.map((label, index) => (
                        <option key={index} value={label}>
                            {label}
                        </option>
                    ))}
                </select>
            </div>
            {selectedLabel && (
                <div>
                    <label>Select Tag Value:</label>
                    <select value={selectedTagValue} onChange={(e) => handleTagValueChange(e.target.value, e.target.options[e.target.selectedIndex].text)}>
                        <option value="">Select Value...</option>
                        {tagValues.map((tagValue, index) => (
                            <option key={index} value={tagValue.id}>
                                {tagValue.name}
                            </option>
                        ))}
                    </select>
                </div>
            )}
        </div>
    );
};

// Prop Types validation
PropertySelection.propTypes = {
    onChange: PropTypes.func.isRequired,
};

export default PropertySelection;
