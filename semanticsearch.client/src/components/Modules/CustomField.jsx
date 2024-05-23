import PropTypes from 'prop-types';

const CustomField = ({ label, type, value, onChange }) => {
    const handleChange = (event) => {
        if (type === 'checkbox') {
            // For checkboxes, toggle the checked state
            onChange(!value);
        } else {
            // For text inputs, update the value from event.target.value
            onChange(event.target.value);
        }
    };

    return (
        <div
            role="button"
            tabIndex={0}
            onClick={handleChange}
            onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') handleChange(e); }}
            style={{ backgroundColor: value ? 'rgba(0, 0, 255, 0.2)' : 'transparent', padding: '5px', borderRadius: '5px', width: '100%', display: 'flex' }}
        >
            {type === 'input' ? (
                <>
                    <label style={{ textTransform: "capitalize", marginRight: '5px', flex: '0', textWrap: 'nowrap' }}>
                        {label}
                    </label>
                    <input
                        type="text"
                        value={value}
                        onChange={handleChange} // Pass the event to handleChange
                        style={{ flex: '2', marginRight: '1px', width: '100%', height: '25px' }}
                    />
                </>
            ) : type === 'checkbox' ? (
                <>
                    <input
                        type="checkbox"
                        checked={value}
                        onChange={() => { }} // Placeholder onChange for checkbox
                        style={{ marginRight: '5px' }}
                    />
                    <label style={{ textTransform: 'capitalize' }}>
                        {label}
                    </label>
                </>
            ) : null}
        </div>
    );
};

CustomField.propTypes = {
    label: PropTypes.string.isRequired,
    type: PropTypes.oneOf(['input', 'checkbox']).isRequired,
    value: PropTypes.oneOfType([
        PropTypes.string,
        PropTypes.bool,
    ]).isRequired,
    onChange: PropTypes.func.isRequired,
};

export default CustomField;