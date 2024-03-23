import React, { useState, useEffect } from 'react';
import { getTags, getLabels } from '../services/api';
import CreateMetadataEntity from './CreateMetadataEntity';

const TagsPage = () => {
    const [tags, setTags] = useState([]);
    const [labels, setLabels] = useState([]);
    const [metadataEntities, setMetadataEntities] = useState({});
    const [selectedLabel, setSelectedLabel] = useState(null); // State for the selected label

    useEffect(() => {
        fetchTags();
        fetchLabels();
    }, []);

    // Gets tags from api
    const fetchTags = async () => {
        try {
            const tagsData = await getTags();
            setTags(tagsData.sort());
        } catch (error) {
            console.error('Error fetching tags:', error);
        }
    };

    // Gets labels from api
    const fetchLabels = async () => {
        try {
            const labelsData = await getLabels();
            setLabels(labelsData);
        } catch (error) {
            console.error('Error fetching labels:', error);
        }
    };

    const handleLabelClick = async (label) => {
        try {
            const data = await getTags(label);
            // Group tags by first letter
            const groupedEntities = {};
            data.forEach(entity => {
                const firstLetter = entity.name.charAt(0).toUpperCase();
                if (!groupedEntities[firstLetter]) {
                    groupedEntities[firstLetter] = [];
                }
                groupedEntities[firstLetter].push(entity);
            });
            setMetadataEntities(groupedEntities);
            setSelectedLabel(label);
        } catch (error) {
            console.error('Error searching metadata entities by label:', error);
        }
    };

    // Function to capitalize a string
const capitalize = (str) => {
    return str.charAt(0).toUpperCase() + str.slice(1);
};

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            <h1>Labels:</h1>
            <div style={{ display: 'flex', flexDirection: 'row', flexWrap: 'wrap' }}>
                {labels.map((label, index) => (
                    <a key={index} href="#" style={{ marginRight: '10px' }} onClick={() => handleLabelClick(label)}>
                        {label}
                    </a>
                ))}
            </div>
            <h1>{selectedLabel ? `${selectedLabel}:` : ''}</h1>
            {Object.entries(tags).map(([letter, tagsForLetter]) => (
                <div key={letter}>
                    <h2>{letter}</h2>
                    <ul>
                        {tagsForLetter.map(tag => (
                            <li key={tag}>{tag}</li>
                        ))}
                    </ul>
                </div>
            ))}
            {Object.entries(metadataEntities).map(([letter, entities]) => (
                <div key={letter}>
                    <h2>{letter}</h2>
                    <ul>
                        {entities.map(entity => (
                            <li style={{ textAlign: 'left' }} key={entity.id}>{capitalize(entity.name)} ({entity.id})</li> // Displaying ID and name
                        ))}
                    </ul>
                </div>
            ))}
            <CreateMetadataEntity></CreateMetadataEntity>
        </div>
    );
};

export default TagsPage;
