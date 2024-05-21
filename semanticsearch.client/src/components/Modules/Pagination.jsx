import { useState, useEffect, useCallback } from 'react';
import PropTypes from 'prop-types';

const Pagination = ({ currentPage, onPageChange, paginationDisabled, count, pageSize }) => {
    const [loading, setLoading] = useState(false);
    const [totalPages, setTotalPages] = useState(1);

    const handlePageChange = useCallback(async (page) => {
        try {
            setLoading(true);
            await onPageChange(page);
        } catch (error) {
            // Handle errors here
            console.error(error);
        } finally {
            setLoading(false);
        }
    }, [onPageChange]);

    useEffect(() => {
        let totalPagesCount = 0;
        if (count && pageSize) {
            totalPagesCount = Math.ceil(count / pageSize);
            setTotalPages(totalPagesCount);
            if (currentPage > totalPagesCount) {
                console.error("Current page is higher than possible (current, maxpage)", currentPage, totalPagesCount);
                handlePageChange(1);
            }
        }
        console.log("Total pages, total items, page size:", totalPagesCount, count, pageSize);
    }, [count, pageSize, currentPage, handlePageChange]);

    const renderPagePicker = () => {
        const pageNumbers = [];
        const maxPagesToShow = 5; // Total pages to show in pagination

        // Calculate the start and end page numbers based on the current page
        let startPage = Math.max(1, currentPage - 2);
        let endPage = Math.min(totalPages, startPage + maxPagesToShow - 1);

        // Adjust the start page if not enough pages are visible
        if (endPage - startPage + 1 < maxPagesToShow) {
            startPage = Math.max(1, endPage - maxPagesToShow + 1);
        }

        // Include the first page if it's not in the visible range
        if (startPage > 1) {
            pageNumbers.push(
                <button
                    key={1}
                    onClick={() => handlePageChange(1)}
                    disabled={loading || paginationDisabled || currentPage === 1}
                    className={currentPage === 1 ? "active" : ""}
                >
                    {1}
                </button>
            );
            if (startPage > 2) {
                pageNumbers.push(
                    <button key="ellipsis-start" disabled>...</button>
                );
            }
        }

        // Render page numbers within the visible range
        for (let i = startPage; i <= endPage; i++) {
            pageNumbers.push(
                <button
                    key={i}
                    onClick={() => handlePageChange(i)}
                    disabled={loading || paginationDisabled || currentPage === i}
                    className={currentPage === i ? "active" : ""}
                >
                    {i}
                </button>
            );
        }

        // Include the last page if it's not in the visible range
        if (endPage < totalPages) {
            if (endPage < totalPages - 1) {
                pageNumbers.push(
                    <button key="ellipsis-end" disabled>...</button>
                );
            }
            pageNumbers.push(
                <button
                    key={totalPages}
                    onClick={() => handlePageChange(totalPages)}
                    disabled={loading || paginationDisabled || currentPage === totalPages}
                    className={currentPage === totalPages ? "active" : ""}
                >
                    {totalPages}
                </button>
            );
        }

        return pageNumbers;
    };

    return (
        <div className="pagination">
            {totalPages > 1 && (
                <>
                    {currentPage > 1 && !paginationDisabled && !loading && (
                        <button disabled={loading || paginationDisabled || currentPage <= 1} onClick={() => handlePageChange(currentPage - 1)}>
                            {'<'}
                        </button>
                    )}
                    {renderPagePicker()}
                    {currentPage < totalPages && !paginationDisabled && !loading && (
                        <button disabled={loading || paginationDisabled || currentPage >= totalPages} onClick={() => handlePageChange(currentPage + 1)}>
                            {'>'}
                        </button>
                    )}
                </>
            )}
            {totalPages <= 1 && (
                <button disabled>{'No more pages'}</button>
            )}
        </div>
    );
};

// Prop Types validation
Pagination.propTypes = {
    currentPage: PropTypes.number.isRequired,
    onPageChange: PropTypes.func.isRequired,
    paginationDisabled: PropTypes.bool.isRequired,
    count: PropTypes.number.isRequired,
    pageSize: PropTypes.number.isRequired,
};

export default Pagination;
