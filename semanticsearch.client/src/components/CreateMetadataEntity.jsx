import React, { useState, useEffect } from 'react';
import { getLabels, createMetadataEntity } from '../services/api';

// TODO ERROR TO USER



const CreateMetadataEntity = () => {
    const [labels, setLabels] = useState([]);
    const [selectedLabel, setSelectedLabel] = useState('');
    const [entityId, setEntityId] = useState('');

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

    const handleLabelChange = (e) => {
        setSelectedLabel(e.target.value);
    };

    const handleEntityIdChange = (e) => {
        setEntityId(e.target.value);
    };

    const handleSubmit = async () => {
        if (!selectedLabel || !entityId) {
            console.error('Label and Entity ID are required');
            return;
        }

        try {
            const response = await createMetadataEntity({ entityLabel: selectedLabel, entityId });
            console.log('Metadata entity created:', response);
            // Reset form after successful submission
            setSelectedLabel('');
            setEntityId('');
        } catch (error) {
            console.error('Error creating metadata entity:', error);
        }
    };

    return (
        <div>
            <h2>Create Metadata Entity</h2>
            <div>
                <label>Select Label:</label>
                <select value={selectedLabel} onChange={handleLabelChange}>
                    <option value="">Select a label...</option>
                    {labels.map((label, index) => (
                        <option key={index} value={label}>{label}</option>
                    ))}
                </select>
            </div>
            <div>
                <label>Enter Entity ID:</label>
                <input type="text" value={entityId} onChange={handleEntityIdChange} />
            </div>
            <button onClick={handleSubmit}>Create Entity</button>
        </div>
    );
};

export default CreateMetadataEntity;
