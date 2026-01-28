window.renderMoodChart = (labels, data) => {
    const canvas = document.getElementById("moodChart");
    if (!canvas) return; // ✅ PREVENT CRASH

    if (window.moodChartInstance) {
        window.moodChartInstance.destroy();
    }

    window.moodChartInstance = new Chart(canvas, {
        type: 'doughnut',
        data: {
            labels: labels,
            datasets: [{
                data: data,
                backgroundColor: [
                    '#34d399',
                    '#60a5fa',
                    '#f87171'
                ],
                borderWidth: 2
            }]
        },
        options: {
            responsive: true,
            plugins: {
                legend: {
                    position: 'bottom'
                }
            }
        }
    });
};

window.renderWordTrendChart = (labels, data) => {
    const canvas = document.getElementById("wordTrendChart");
    if (!canvas) return; // ✅ PREVENT CRASH

    if (window.wordTrendInstance) {
        window.wordTrendInstance.destroy();
    }

    window.wordTrendInstance = new Chart(canvas, {
        type: 'line',
        data: {
            labels: labels,
            datasets: [{
                label: 'Word Count',
                data: data,
                borderColor: '#6366f1',
                backgroundColor: 'rgba(99,102,241,0.15)',
                fill: true,
                tension: 0.4,
                pointRadius: 4
            }]
        },
        options: {
            responsive: true,
            scales: {
                y: { beginAtZero: true }
            }
        }
    });
};
