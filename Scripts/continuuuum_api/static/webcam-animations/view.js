(function () {
  "use strict";

  var Session = window.ContinuuuumUserSession;
  if (window.ContinuuuumNav) {
    ContinuuuumNav.mount({ app: "webcam-animations", theme: "dark" });
  }

  var params = new URLSearchParams(location.search);
  var docId = (params.get("docId") || "").trim();
  var meta = document.getElementById("wa-view-meta");
  var status = document.getElementById("wa-view-status");
  var video = document.getElementById("wa-view-video");
  var deleteBtn = document.getElementById("wa-view-delete");
  var uscLink = document.getElementById("wa-view-usc");
  var currentDoc = null;

  function setStatus(text) {
    if (status) status.textContent = text || "";
  }

  function headers() {
    if (Session && Session.getHeaders) return Session.getHeaders();
    return {};
  }

  function canDelete(doc) {
    if (!doc) return false;
    if (Session && Session.isAdmin && Session.isAdmin()) return true;
    var user = Session && Session.getUserId ? Session.getUserId() : "";
    return !!(doc.createdBy && user && doc.createdBy === user);
  }

  function syncActions(doc) {
    currentDoc = doc;
    if (uscLink) {
      if (doc && doc.uscUrl) {
        uscLink.hidden = false;
        uscLink.href = doc.uscUrl;
      } else {
        uscLink.hidden = true;
      }
    }
    if (deleteBtn) deleteBtn.hidden = !canDelete(doc);
  }

  if (!docId) {
    if (meta) meta.textContent = "Missing docId.";
    setStatus("Open View from a finished recording.");
    return;
  }

  if (meta) meta.textContent = docId;

  fetch("/api/webcam-animations/" + encodeURIComponent(docId), {
    credentials: "include",
    headers: headers(),
  })
    .then(function (res) {
      return res.json().then(function (doc) {
        if (!res.ok) throw new Error(doc.error || "recording not found");
        return doc;
      });
    })
    .then(function (doc) {
      var bits = [
        doc.id,
        doc.webcamAnimKind || "",
        doc.model_spec || "",
        (doc.queueStatus || "") + (doc.queueError ? " — " + doc.queueError : ""),
      ].filter(Boolean);
      if (meta) meta.textContent = bits.join(" · ");
      syncActions(doc);
      if (video) {
        video.src = "/api/webcam-animations/" + encodeURIComponent(docId) + "/video";
        video.addEventListener("error", function () {
          setStatus("Uploaded video is not available for this take.");
        });
      }
      return fetch("/api/webcam-animations/" + encodeURIComponent(docId) + "/posetrack", {
        credentials: "include",
        headers: headers(),
      }).then(function (res) {
        if (!res.ok) {
          setStatus("Video ready. Pose track is not available yet.");
          return null;
        }
        return res.json();
      });
    })
    .then(function (track) {
      if (!track) return;
      var samples = track.samples || [];
      var times = {};
      samples.forEach(function (s) {
        times[s.timeMs] = true;
      });
      setStatus(
        "Pose track " +
          (track.modelSpec || "") +
          " · " +
          Object.keys(times).length +
          " frames · " +
          samples.length +
          " samples"
      );
    })
    .catch(function (err) {
      if (meta) meta.textContent = docId;
      setStatus(String(err.message || err));
    });

  if (deleteBtn) {
    deleteBtn.addEventListener("click", function () {
      if (!canDelete(currentDoc)) {
        setStatus("Admin or the creating user can delete this take.");
        return;
      }
      if (!window.confirm("Delete this webcam take?")) return;
      deleteBtn.disabled = true;
      fetch("/api/webcam-animations/" + encodeURIComponent(docId), {
        method: "DELETE",
        credentials: "include",
        headers: headers(),
      })
        .then(function (res) {
          return res.json().then(function (body) {
            if (!res.ok) throw new Error(body.error || "delete failed");
            return body;
          });
        })
        .then(function () {
          location.href = "/webcam-animations";
        })
        .catch(function (err) {
          deleteBtn.disabled = false;
          setStatus(String(err.message || err));
        });
    });
  }

  if (Session && Session.onChange) {
    Session.onChange(function () {
      syncActions(currentDoc);
    });
  }
})();
