window.addEventListener("scroll", function () {
    const nav = document.querySelector(".navbar");
    if (window.scrollY > 80) {
        nav.classList.add("scrolled");
    } else {
        nav.classList.remove("scrolled");
    }
});

const btn = document.getElementById("backToTop");

if (btn) {
    document.addEventListener("scroll", () => {
        const scroll = document.documentElement.scrollTop;

        btn.style.display = scroll > 300 ? "block" : "none";
    });

    btn.addEventListener("click", (e) => {
        e.preventDefault();
        document.documentElement.scrollTo({
            top: 0,
            behavior: "smooth"
        });
    });
}
$(() => {
    const $form = $('#bookingForm');

    $form.on('submit', function () {
        if (this.checkValidity()) {
            $('#loadingOverlay').removeClass('d-none');
        }
    });
});
$('#checkAll').on('change', function () {
    $('input[name="ids"]').prop('checked', $(this).prop('checked'));
});
$(document).on('click', '#btnDeleteSelect', function (e) {

    e.preventDefault();

    let checked = $('input[name="ids"]:checked').length;

    if (checked === 0) {
        Swal.fire({
            icon: 'warning',
            title: 'Chưa chọn sản phẩm',
            text: 'Vui lòng chọn ít nhất 1 sản phẩm!'
        });
        return;
    }

    Swal.fire({
        title: 'Xác nhận xoá?',
        text: `Bạn sắp xoá ${checked} sản phẩm!`,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Xoá ngay',
        cancelButtonText: 'Huỷ',
        confirmButtonColor: '#d33'
    }).then((result) => {
        if (result.isConfirmed) {
            $(this).closest('form').trigger('submit');
        }
    });
});
$(document).on('click', '#btnDeleteAll', function () {

    Swal.fire({
        title: 'Xoá toàn bộ?',
        text: 'Hành động này không thể hoàn tác!',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Xoá tất cả',
        cancelButtonText: 'Huỷ',
        confirmButtonColor: '#d33'
    }).then((result) => {
        if (result.isConfirmed) {
            window.location.href = "/Admin/ProductAdmin/DeleteAll";
        }
    });
});
(function () {
    "use strict";

    const SELECTOR = ".customer-swiper";

    const SWIPER_OPTIONS = {
        slidesPerView: 1,
        spaceBetween: 20,
        speed: 500,
        watchOverflow: true,
        a11y: {
            prevSlideMessage: "Previous review",
            nextSlideMessage: "Next review"
        },
        navigation: {
            nextEl: ".swiper-next",
            prevEl: ".swiper-prev"
        },
        breakpoints: {
            768: { slidesPerView: 2, spaceBetween: 24 },
            992: { slidesPerView: 3, spaceBetween: 30 }
        }
    };

    function initCustomerSliders() {
        const sliders = document.querySelectorAll(SELECTOR);
        if (!sliders.length || typeof Swiper === "undefined") return;

        sliders.forEach(function (el) {
            new Swiper(el, SWIPER_OPTIONS);
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initCustomerSliders);
    } else {
        initCustomerSliders();
    }
})();
document.addEventListener("DOMContentLoaded", function () {
    const modalEl = document.getElementById("imageModal");
    const modalImg = document.getElementById("modalImage");
    if (!modalEl || !modalImg) return;

    const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    let scale = 1;

    // Bấm vào ảnh trong khu vực ảnh sản phẩm thì mở popup
    document.addEventListener("click", function (e) {
        const img = e.target.closest(".product-gallery-main img");
        if (!img) return;

        modalImg.src = img.src;
        scale = 1;
        modalImg.style.transform = "scale(1)";
        modalImg.style.transformOrigin = "center center";
        modal.show();
    });

    // Lăn chuột để zoom trong popup
    modalImg.addEventListener("wheel", function (e) {
        e.preventDefault();
        const rect = modalImg.getBoundingClientRect();
        const x = ((e.clientX - rect.left) / rect.width) * 100;
        const y = ((e.clientY - rect.top) / rect.height) * 100;

        scale += e.deltaY < 0 ? 0.25 : -0.25;
        scale = Math.max(1, Math.min(scale, 5));

        modalImg.style.transformOrigin = `${x}% ${y}%`;
        modalImg.style.transform = `scale(${scale})`;
        modalImg.style.cursor = scale > 1 ? "zoom-out" : "zoom-in";
    }, { passive: false });

    // Đóng popup thì reset mức zoom
    modalEl.addEventListener("hidden.bs.modal", function () {
        scale = 1;
        modalImg.style.transform = "scale(1)";
    });
});
let lastScrollTop = 0;
const bottomNav = document.querySelector(".ios-bottom-nav");
// thanh bottom
window.addEventListener("scroll", function () {

    let currentScroll =
        window.pageYOffset || document.documentElement.scrollTop;

    // Vuốt xuống -> ẩn
    if (currentScroll > lastScrollTop && currentScroll > 100) {

        bottomNav.classList.add("hide-nav");

    }
    // Vuốt lên -> hiện
    else {

        bottomNav.classList.remove("hide-nav");

    }

    lastScrollTop = currentScroll <= 0 ? 0 : currentScroll;
});
$(function () {

    var $nav = $(".luxury-nav");

    if (!$nav.length) return;

    $nav.find(".nav-indicator").remove();

    var $indicator = $('<span class="nav-indicator"></span>');
    $nav.append($indicator);

    // Lấy tất cả menu desktop
    var $links = $nav.find(
        ".navbar-nav.d-none.d-lg-flex > .nav-item > .nav-link"
    );

    var currentPath = window.location.pathname
        .replace(/\/+$/, "")
        .toLowerCase();

    var $activeLink = $();

    $links.each(function () {

        var $link = $(this);
        var href = $link.attr("href");

        if (!href) return;

        var linkPath = new URL(
            href,
            window.location.origin
        ).pathname
            .replace(/\/+$/, "")
            .toLowerCase();

        if (linkPath === currentPath) {
            $activeLink = $link;
        }

    });
    function moveIndicator($link, animate) {

        if (!$link.length) return;

        var navLeft = $nav.offset().left;
        var linkLeft = $link.offset().left;

        if (!animate) {
            $indicator.css("transition", "none");
        }

        $indicator.css({
            left: (linkLeft - navLeft) + "px",
            width: $link.outerWidth() + "px"
        });

        if (!animate) {

            $indicator[0].offsetHeight;

            $indicator.css(
                "transition",
                "left 0.35s cubic-bezier(.4,0,.2,1), " +
                "width 0.35s cubic-bezier(.4,0,.2,1)"
            );
        }
    }

    if ($activeLink.length) {
        moveIndicator($activeLink, false);
    }

    $links.on("mouseenter", function () {

        moveIndicator($(this), true);

    });

    $nav.on("mouseleave", function () {

        if ($activeLink.length) {
            moveIndicator($activeLink, true);
        }
    });
});

$(function () {
    const $searchInputs = $(".live-search-input");
    if (!$searchInputs.length) return;
    $searchInputs.each(function () {
        const $input = $(this);
        const $searchBox = $input.closest(".live-search-box");
        const $resultsBox = $searchBox.find(".search-results-dropdown");

        if (!$resultsBox.length) return;

        let debounceTimer;
        let abortController;

        // Hiển thị dropdown
        function showDropdown() {
            $resultsBox.show();
        }

        // Ẩn dropdown
        function hideDropdown() {
            $resultsBox.hide();
        }
        function clearDropdown() {
            $resultsBox.empty();
            hideDropdown();
        }
        // Hiển thị thông báo
        function showMessage(message) {
            $resultsBox.empty();

            $("<div>")
                .addClass("search-item")
                .text(message)
                .appendTo($resultsBox);

            showDropdown();
        }

        // Render kết quả tìm kiếm
        function renderResults(data) {

            $resultsBox.empty();

            if (!Array.isArray(data) || data.length === 0) {
                showMessage("No results found.");
                return;
            }

            $.each(data, function (i, item) {

                const $link = $("<a>")
                    .attr("href", item.url || "#")
                    .addClass("search-item");

                // Ảnh
                const $img = $("<img>")
                    .attr("src", item.image || "/images/no-image.png")
                    .attr("alt", item.title || "Product")
                    .attr("loading", "lazy");

                // Nội dung
                const $info = $("<div>").addClass("search-item-info");

                const $title = $("<span>")
                    .addClass("search-item-title")
                    .text(item.title || "");

                const $meta = $("<span>").addClass("search-item-meta");

                // Chỉ hiển thị loại, không hiển thị giá
                $meta.text(item.type || "");

                $info.append($title, $meta);
                $link.append($img, $info);

                $resultsBox.append($link);
            });

            showDropdown();
        }

        // Nhập từ khóa
        $input.on("input", function () {

            const keyword = $input.val().trim();

            clearTimeout(debounceTimer);
            if (abortController) {
                abortController.abort();
            }

            if (keyword.length < 2) {
                clearDropdown();
                return;
            }
            debounceTimer = setTimeout(function () {
                abortController = new AbortController();
                showMessage("Searching...");

                $.ajax({
                    url: "/Search/LiveSearch",
                    method: "GET",
                    data: { keyword: keyword },
                    dataType: "json",
                    headers: {
                        "Accept": "application/json"
                    },
                    signal: abortController.signal
                })
                    .done(function (data) {
                        if ($input.val().trim() !== keyword) return;
                        renderResults(data);
                    })
                    .fail(function (jqXHR, textStatus) {
                        if (textStatus === "abort") return;
                        console.error("Live Search Error:", textStatus);
                        showMessage("Search failed. Please try again.");
                    });

            }, 300);

        });

        $input.on("keydown", function (e) {
            if (e.key === "Escape") {
                hideDropdown();
            }
        });
        $input.on("focus", function () {

            if ($input.val().trim().length >= 2 &&
                $resultsBox.children().length > 0) {
                showDropdown();
            }

        });

    });

    $(document).on("click", function (e) {

        $(".live-search-box").each(function () {

            const $box = $(this);

            if (!$box.is(e.target) && $box.has(e.target).length === 0) {
                $box.find(".search-results-dropdown").hide();
            }

        });

    });

});
