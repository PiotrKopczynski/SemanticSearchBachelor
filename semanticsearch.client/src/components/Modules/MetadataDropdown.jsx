import { useState } from 'react';
import PropTypes from 'prop-types';
import CustomField from '@modules/CustomField';
import { getTags } from '@api';
import { useMsal } from "@azure/msal-react";

const MetadataDropdown = ({ label, onChange }) => {
    const [tags, setTags] = useState([]);
    const [tagsFetched, setTagsFetched] = useState(false);
    const [enabled, setEnabled] = useState(false);
    const [checked, setChecked] = useState([]);
    const { accounts, instance } = useMsal();

    const handleLabelClick = async () => {
        try {
            if (!enabled) {
                setEnabled(true);
                if (!tagsFetched) {
                    const data = await getTags(accounts, instance, label);
                    setTags(data);
                    setTagsFetched(true);
                }
            } else {
                setEnabled(false);
            }
            console.log(`Dropdown ${label} is ${!enabled ? 'enabled' : 'disabled'}`);
        } catch (error) {
            console.error('Error searching metadata entities by label:', error);
        }
    };

    const handleCheckboxChange = (tagId, isChecked) => {
        if (isChecked) {
            // If the checkbox is checked, add the tag to the checked array
            setChecked((prevChecked) => [...prevChecked, tagId]);
            onChange(tagId);
        } else {
            // If the checkbox is unchecked, remove the tag from the checked array
            setChecked((prevChecked) => prevChecked.filter((tag) => tag !== tagId));
            onChange(tagId);
        }
    };

    return (
        <div className={`meta-dropdown ${enabled ? 'enabled' : ''}`} style={{ borderBottom: '1px solid gray' }}>
            <p
                role="button"
                tabIndex={0}
                onClick={handleLabelClick}
                onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') handleLabelClick(e); }}
                style={{ cursor: 'pointer', textTransform: 'capitalize', fontWeight: 'bold' }}
            >
                {label}&nbsp;&nbsp;{enabled ? '▼' : '▲'}
            </p>
            <div className={`dropdown-content ${enabled ? 'enabled' : ''}`}>
                {enabled &&
                    tags.map((tag) => (
                        <CustomField
                            key={tag.id}
                            label={tag.name}
                            type="checkbox"
                            value={checked.includes(tag.id)} // Set value based on whether the tag name is in checked array
                            onChange={(isChecked) => handleCheckboxChange(tag.id, isChecked)}
                        />
                    ))}
            </div>
        </div>
    );
};

// Prop Types validation
MetadataDropdown.propTypes = {
    label: PropTypes.string.isRequired,
    onChange: PropTypes.func.isRequired,
};

export default MetadataDropdown;
