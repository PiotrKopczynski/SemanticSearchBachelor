import React, { useState, useEffect } from 'react';
import { getLabels, getTags } from '../../services/api';

const PropertySelection = () => {
    const [labels, setLabels] = useState([]);
    const [selectedLabel, setSelectedLabel] = useState('');
    const [tagValues, setTagValues] = useState([]);
    const [selectedTagValue, setSelectedTagValue] = useState('');

    useEffect(() => {
        fetchLabels();
    }, []);

    const fetchLabels = async () => {
        try {
            const labelsData = await getLabels();
            setLabels(labelsData);
        } catch (error) {
            console.error('Error fetching labels:', error);
        }
    };

    const handleLabelChange = async (label) => {
        setSelectedLabel(label);
        try {
            if (label) {
                const tagValuesData = await getTags(label);
                setTagValues(tagValuesData);
            }
        } catch (error) {
            console.error(`Error fetching tag values for label "${label}":`, error);
        }
    };

    const handleTagValueChange = (value) => {
        setSelectedTagValue(value);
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
                    <select value={selectedTagValue} onChange={(e) => handleTagValueChange(e.target.value)}>
                        <option value="">Select Value...</option>
                        {tagValues.map((tagValue, index) => (
                            <option key={index} value={tagValue}>
                                {tagValue}
                            </option>
                        ))}
                    </select>
                </div>
            )}
        </div>
    );
};

export default PropertySelection;
