const COURSE_API_URL = "http://localhost:5101";
const REGISTRATION_API_URL = "http://localhost:5102";
const SIGNALR_URL = "http://localhost:5104/hubs/notification";

const STUDENT_ID = 2;

let registeredCourseIds = new Set();
let courses = [];
let connection = null;

// ==========================================
// 1. TẢI DANH SÁCH HỌC PHẦN
// ==========================================

async function loadCourses() {
  const tableBody = document.getElementById("courseTableBody");

  try {
    const courseResponse = await fetch(`${COURSE_API_URL}/courses`);

    if (!courseResponse.ok) {
      throw new Error("Không thể tải danh sách học phần.");
    }

    courses = await courseResponse.json();

    const registrationResponse = await fetch(
      `${REGISTRATION_API_URL}/students/${STUDENT_ID}/registrations`,
    );

    if (!registrationResponse.ok) {
      throw new Error("Không thể tải danh sách đăng ký.");
    }

    const registrations = await registrationResponse.json();

    registeredCourseIds = new Set(
      registrations
        .filter((r) => r.status === "Registered")
        .map((r) => Number(r.courseSectionId)),
    );

    tableBody.innerHTML = "";

    let totalAvailable = 0;

    courses.forEach((course) => {
      const courseId = Number(course.id);
      const isRegistered = registeredCourseIds.has(courseId);
      const isFull = course.remainingSeats <= 0;

      totalAvailable += course.remainingSeats;

      const row = document.createElement("tr");

      row.innerHTML = `
        <td>${course.courseCode}</td>
        <td>${course.courseName}</td>
        <td>${course.sectionCode}</td>
        <td>${course.capacity}</td>
        <td>${course.registeredCount}</td>
        <td>${course.remainingSeats}</td>
        <td>
          <button
            class="register-btn"
            data-course-id="${courseId}"
            ${isRegistered || isFull ? "disabled" : ""}
          >
            ${isRegistered ? "Đã đăng ký" : isFull ? "Đã đầy" : "Đăng ký"}
          </button>
        </td>
      `;

      tableBody.appendChild(row);
    });

    document.getElementById("totalCourses").textContent = courses.length;

    document.getElementById("registeredCourses").textContent =
      registeredCourseIds.size;

    document.getElementById("availableSeats").textContent = totalAvailable;

    // Gắn sự kiện cho nút đăng ký
    document.querySelectorAll(".register-btn").forEach((button) => {
      button.addEventListener("click", async () => {
        const courseId = Number(button.dataset.courseId);
        await registerCourse(courseId, button);
      });
    });
  } catch (error) {
    console.error("Lỗi tải dữ liệu:", error);

    tableBody.innerHTML = `
      <tr>
        <td colspan="7">
          Không thể tải dữ liệu. Vui lòng kiểm tra API.
        </td>
      </tr>
    `;
  }
}

// ==========================================
// 2. ĐĂNG KÝ HỌC PHẦN
// ==========================================

async function registerCourse(courseSectionId, button) {
  if (registeredCourseIds.has(courseSectionId)) {
    alert("Bạn đã đăng ký học phần này!");
    return;
  }

  if (!confirm("Bạn có chắc chắn muốn đăng ký học phần này không?")) {
    return;
  }

  try {
    button.disabled = true;
    button.textContent = "Đang xử lý...";

    const response = await fetch(`${REGISTRATION_API_URL}/registrations`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        studentId: STUDENT_ID,
        courseSectionId: courseSectionId,
      }),
    });

    const result = await response.json().catch(() => ({}));

    if (!response.ok) {
      throw new Error(
        result.message || result.title || "Đăng ký học phần thất bại.",
      );
    }

    alert(result.message || "Đăng ký học phần thành công!");

    await loadCourses();
  } catch (error) {
    console.error("Lỗi đăng ký:", error);

    alert(error.message || "Không thể kết nối Registration API.");

    button.disabled = false;
    button.textContent = "Đăng ký";
  }
}

// ==========================================
// 3. THAM GIA SIGNALR GROUP
// ==========================================

async function joinCourseGroups() {
  if (
    !connection ||
    connection.state !== signalR.HubConnectionState.Connected
  ) {
    return;
  }

  for (const course of courses) {
    try {
      await connection.invoke("JoinCourse", Number(course.id));

      console.log(`Đã tham gia nhóm course-${course.id}`);
    } catch (error) {
      console.error(`Không thể tham gia nhóm course-${course.id}:`, error);
    }
  }
}

// ==========================================
// 4. KẾT NỐI SIGNALR
// ==========================================

async function startSignalR() {
  if (typeof signalR === "undefined") {
    console.error("Không tải được thư viện SignalR.");
    updateSignalRStatus(false);
    return;
  }

  connection = new signalR.HubConnectionBuilder()
    .withUrl(SIGNALR_URL)
    .withAutomaticReconnect()
    .build();

  // Cho phép kiểm tra kết nối từ Console
  window.signalRConnection = connection;

  // Nhận sự kiện từ Notification Service
  connection.on("RegistrationUpdated", async (event) => {
    console.log("Nhận sự kiện SignalR:", event);

    // Tải lại số lượng chỗ và trạng thái đăng ký
    await loadCourses();
  });

  // Khi kết nối lại sau khi mất mạng
  connection.onreconnected(async () => {
    console.log("SignalR đã kết nối lại.");

    updateSignalRStatus(true);

    await loadCourses();
    await joinCourseGroups();
  });

  connection.onreconnecting(() => {
    console.warn("SignalR đang kết nối lại...");
    updateSignalRStatus(false);
  });

  connection.onclose(() => {
    console.warn("SignalR đã ngắt kết nối.");
    updateSignalRStatus(false);

    // Thử kết nối lại nếu kết nối đã đóng hoàn toàn
    setTimeout(() => {
      if (
        connection &&
        connection.state === signalR.HubConnectionState.Disconnected
      ) {
        startSignalR();
      }
    }, 5000);
  });

  try {
    await connection.start();

    console.log("Đã kết nối SignalR thành công.");

    updateSignalRStatus(true);

    await joinCourseGroups();
  } catch (error) {
    console.error("Không thể kết nối SignalR:", error);

    updateSignalRStatus(false);

    setTimeout(() => {
      startSignalR();
    }, 5000);
  }
}

// ==========================================
// 5. CẬP NHẬT TRẠNG THÁI KẾT NỐI
// ==========================================

function updateSignalRStatus(isConnected) {
  const status = document.querySelector(".live-status");

  if (!status) return;

  if (isConnected) {
    status.textContent = "● Đang kết nối thời gian thực";
  } else {
    status.textContent = "● Đang mất kết nối...";
  }
}

// ==========================================
// 6. KHỞI CHẠY ỨNG DỤNG
// ==========================================

async function initializeApp() {
  await loadCourses();

  await startSignalR();
}

initializeApp();
