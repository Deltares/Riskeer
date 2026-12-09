// Copyright (C) Stichting Deltares and State of the Netherlands 2026. All rights reserved.
//
// This file is part of Riskeer.
//
// Riskeer is free software: you can redistribute it and/or modify
// it under the terms of the GNU Lesser General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU Lesser General Public License for more details.
//
// You should have received a copy of the GNU Lesser General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.
//
// All names, logos, and references to "Deltares" are registered trademarks of
// Stichting Deltares and remain full property of Stichting Deltares at all times.
// All rights reserved.

using System;
using System.Collections.Generic;
using Core.Common.Base.Data;
using Core.Common.Base.Service;
using Core.Common.Base.Storage;
using Core.Common.TestUtil;
using NSubstitute;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace Core.Gui.Test
{
    [TestFixture]
    public class SaveProjectActivityTest
    {
        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void Constructor_ExpectedValues(bool savingExistingProject)
        {
            // Setup
            var storeProject = Substitute.For<IStoreProject>();
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();

            // Call
            var activity = new SaveProjectActivity(project, "", savingExistingProject, storeProject, projectOwner);

            // Assert
            Assert.IsInstanceOf<Activity>(activity);
            Assert.IsNull(activity.ProgressText);
            Assert.AreEqual(ActivityState.None, activity.State);

            string exitingPrefix = savingExistingProject ? "bestaand " : "";
            string expectedName = $"Opslaan van {exitingPrefix}project";
            Assert.AreEqual(expectedName, activity.Description);
        }

        [Test]
        public void Constructor_FilePathNull_ThrowsArgumentNullException()
        {
            // Setup
            var storeProject = Substitute.For<IStoreProject>();
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();

            // Call
            Action call = () => new SaveProjectActivity(project, null, true, storeProject, projectOwner);

            // Assert
            string paramName = Assert.Throws<ArgumentNullException>(call).ParamName;
            Assert.AreEqual("filePath", paramName);
        }

        [Test]
        public void Constructor_ProjectNull_ThrowsArgumentNullException()
        {
            // Setup
            var storeProject = Substitute.For<IStoreProject>();
            var projectOwner = Substitute.For<IProjectOwner>();

            // Call
            Action call = () => new SaveProjectActivity(null, "", true, storeProject, projectOwner);

            // Assert
            string paramName = Assert.Throws<ArgumentNullException>(call).ParamName;
            Assert.AreEqual("project", paramName);
        }

        [Test]
        public void Constructor_StoreProjectNull_ThrowsArgumentNullException()
        {
            // Setup
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();

            // Call
            Action call = () => new SaveProjectActivity(project, "", true, null, projectOwner);

            // Assert
            string paramName = Assert.Throws<ArgumentNullException>(call).ParamName;
            Assert.AreEqual("storeProject", paramName);
        }

        [Test]
        public void Constructor_ProjectOwnerNull_ThrowsArgumentNullException()
        {
            // Setup
            var project = Substitute.For<IProject>();
            var storeProject = Substitute.For<IStoreProject>();

            // Call
            Action call = () => new SaveProjectActivity(project, "", true, storeProject, null);

            // Assert
            string paramName = Assert.Throws<ArgumentNullException>(call).ParamName;
            Assert.AreEqual("projectOwner", paramName);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void Run_UnstagedProject_StageAndSaveProjectWithoutAdditionalLogMessages(bool saveExistingProject)
        {
            // Setup
            const string filePath = "A";
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(false);

            var activity = new SaveProjectActivity(project, filePath, saveExistingProject, storeProject, projectOwner);

            // Call
            Action call = () => activity.Run();

            // Assert
            string prefix = saveExistingProject ? "bestaand " : "";
            TestHelper.AssertLogMessageIsGenerated(call, $"Opslaan van {prefix}project is gestart.", 1);
            Assert.AreEqual(ActivityState.Executed, activity.State);
            Received.InOrder(() =>
            {
                storeProject.StageProject(project);
                storeProject.SaveProjectAs(filePath);
            });
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void Run_AlreadyStagedProject_SaveProjectWithoutAdditionalLogMessages(bool saveExistingProject)
        {
            // Setup
            const string filePath = "A";
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(true);

            var activity = new SaveProjectActivity(project, filePath, saveExistingProject, storeProject, projectOwner);

            // Call
            Action call = () => activity.Run();

            // Assert
            string prefix = saveExistingProject ? "bestaand " : "";
            TestHelper.AssertLogMessageIsGenerated(call, $"Opslaan van {prefix}project is gestart.", 1);
            Assert.AreEqual(ActivityState.Executed, activity.State);
            storeProject.Received(1).SaveProjectAs(filePath);
            storeProject.DidNotReceive().StageProject(project);
        }

        [Test]
        [TestCaseSource(nameof(GetExceptions))]
        public void Run_SaveProjectAsThrowsException_FailedWithAdditionalLogMessages(Exception exception, string errorMessage)
        {
            // Setup
            const string filePath = "A";

            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(true);
            storeProject.When(sp => sp.SaveProjectAs(filePath)).Throw(exception);

            var activity = new SaveProjectActivity(project, filePath, false, storeProject, projectOwner);

            // Call
            Action call = () => activity.Run();

            // Assert
            TestHelper.AssertLogMessagesWithLevelAreGenerated(call,
                                                              new[]
                                                              {
                                                                  Tuple.Create("Opslaan van project is gestart.", LogLevelConstant.Info),
                                                                  Tuple.Create(errorMessage, LogLevelConstant.Error)
                                                              }, 2);
            Assert.AreEqual(ActivityState.Failed, activity.State);
        }

        [Test]
        [TestCaseSource(nameof(GetExceptions))]
        public void Run_SaveExistingProjectAsThrowsException_FailedWithAdditionalLogMessages(Exception exception, string errorMessage)
        {
            // Setup
            const string filePath = "A";

            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(true);
            storeProject.When(sp => sp.SaveProjectAs(filePath)).Throw(exception);

            var activity = new SaveProjectActivity(project, filePath, true, storeProject, projectOwner);

            // Call
            Action call = () => activity.Run();

            // Assert
            TestHelper.AssertLogMessagesWithLevelAreGenerated(call,
                                                              new[]
                                                              {
                                                                  Tuple.Create("Opslaan van bestaand project is gestart.", LogLevelConstant.Info),
                                                                  Tuple.Create(errorMessage, LogLevelConstant.Error)
                                                              }, 2);
            Assert.AreEqual(ActivityState.Failed, activity.State);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void Run_UnstagedProject_ExpectedProgressMessages(bool saveExistingProject)
        {
            // Setup
            const string filePath = "A";
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(false);

            var progressMessages = new List<string>();

            var activity = new SaveProjectActivity(project, filePath, saveExistingProject, storeProject, projectOwner);
            activity.ProgressChanged += (sender, args) =>
            {
                Assert.AreSame(activity, sender);
                Assert.AreEqual(EventArgs.Empty, args);

                progressMessages.Add(activity.ProgressText);
            };

            // Call
            activity.Run();

            // Assert
            int totalSteps = saveExistingProject ? 2 : 3;
            string[] expectedProgressMessages =
            {
                $"Stap 1 van {totalSteps} | Voorbereidingen opslaan",
                $"Stap 2 van {totalSteps} | Project opslaan"
            };
            CollectionAssert.AreEqual(expectedProgressMessages, progressMessages);
            Received.InOrder(() =>
            {
                storeProject.StageProject(project);
                storeProject.SaveProjectAs(filePath);
            });
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void Run_AlreadyStagedProject_ExpectedProgressMessages(bool saveExistingProject)
        {
            // Setup
            const string filePath = "A";
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(true);

            var progressMessages = new List<string>();

            var activity = new SaveProjectActivity(project, filePath, saveExistingProject, storeProject, projectOwner);
            activity.ProgressChanged += (sender, args) =>
            {
                Assert.AreSame(activity, sender);
                Assert.AreEqual(EventArgs.Empty, args);

                progressMessages.Add(activity.ProgressText);
            };

            // Call
            activity.Run();

            // Assert
            int totalSteps = saveExistingProject ? 1 : 2;
            string[] expectedProgressMessages =
            {
                $"Stap 1 van {totalSteps} | Project opslaan"
            };
            CollectionAssert.AreEqual(expectedProgressMessages, progressMessages);
            storeProject.Received(1).SaveProjectAs(filePath);
            storeProject.DidNotReceive().StageProject(project);
        }

        [Test]
        public void GivenSaveProjectActivityAndSuccessfullySavedNewProject_WhenFinishingSaveProjectActivity_ThenUpdateProjectAndProjectOwnerWithMessage()
        {
            // Given
            const string fileName = "A";
            string filePath = $@"C:\\folder\{fileName}.rtd";

            var storeProject = Substitute.For<IStoreProject>();
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();

            var activity = new SaveProjectActivity(project, filePath, false, storeProject, projectOwner);
            activity.Run();

            // Precondition
            Assert.AreEqual(ActivityState.Executed, activity.State);

            // When
            Action call = () =>
            {
                activity.LogState();
                activity.Finish();
            };

            // Then
            Tuple<string, LogLevelConstant> expectedMessage = Tuple.Create("Opslaan van project is gelukt.",
                                                                           LogLevelConstant.Info);
            TestHelper.AssertLogMessageWithLevelIsGenerated(call, expectedMessage, 1);
            Assert.AreEqual(ActivityState.Finished, activity.State);
            Assert.AreEqual(fileName, project.Name);
            projectOwner.Received(1).SetProject(project, filePath);
            project.Received(1).NotifyObservers();
        }

        [Test]
        public void GivenSaveProjectActivityAndSuccessfullySavedExistingProject_WhenFinishingSaveProjectActivity_ThenDoNotUpdateProjectAndProjectOwnerWithMessage()
        {
            // Given
            const string fileName = "A";
            string filePath = $@"C:\\folder\{fileName}.rtd";

            var storeProject = Substitute.For<IStoreProject>();
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();

            var activity = new SaveProjectActivity(project, filePath, true, storeProject, projectOwner);
            activity.Run();

            // Precondition
            Assert.AreEqual(ActivityState.Executed, activity.State);

            // When
            Action call = () =>
            {
                activity.LogState();
                activity.Finish();
            };

            // Then
            Tuple<string, LogLevelConstant> expectedMessage = Tuple.Create("Opslaan van bestaand project is gelukt.",
                                                                           LogLevelConstant.Info);
            TestHelper.AssertLogMessageWithLevelIsGenerated(call, expectedMessage, 1);
            Assert.AreEqual(ActivityState.Finished, activity.State);
            projectOwner.DidNotReceive().SetProject(Arg.Any<IProject>(), Arg.Any<string>());
            project.DidNotReceive().NotifyObservers();
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void Finish_SuccessfullySavedNewProject_ExpectedProgressMessages(bool hasStagedProject)
        {
            // Setup
            const string fileName = "A";
            string filePath = $@"C:\\folder\{fileName}.rtd";

            var project = Substitute.For<IProject>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(hasStagedProject);
            var projectOwner = Substitute.For<IProjectOwner>();

            var activity = new SaveProjectActivity(project, filePath, false, storeProject, projectOwner);
            activity.Run();

            // Precondition
            Assert.AreEqual(ActivityState.Executed, activity.State);

            var progressMessages = new List<string>();
            activity.ProgressChanged += (sender, args) =>
            {
                Assert.AreSame(activity, sender);
                Assert.AreEqual(EventArgs.Empty, args);

                progressMessages.Add(activity.ProgressText);
            };

            // Call
            activity.Finish();

            // Assert
            int totalSteps = hasStagedProject ? 2 : 3;
            string[] expectedProgressMessages =
            {
                $"Stap {totalSteps} van {totalSteps} | Initialiseren van opgeslagen project"
            };
            CollectionAssert.AreEqual(expectedProgressMessages, progressMessages);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void GivenActivityStagingProject_WhenCancelling_ThenProjectNotSavedWithAdditionalLogMessages(bool saveExistingProject)
        {
            // Given
            const string filePath = "A";
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(false);

            var activity = new SaveProjectActivity(project, filePath, saveExistingProject, storeProject, projectOwner);
            activity.ProgressChanged += (sender, args) => activity.Cancel();

            // When
            Action call = () =>
            {
                activity.Run(); // Cancel called mid-progress
                activity.LogState();
                activity.Finish();
            };

            // Then
            string prefix = saveExistingProject ? "bestaand " : "";
            TestHelper.AssertLogMessagesWithLevelAreGenerated(call,
                                                              new[]
                                                              {
                                                                  Tuple.Create($"Opslaan van {prefix}project is gestart.",
                                                                               LogLevelConstant.Info),
                                                                  Tuple.Create($"Opslaan van {prefix}project is geannuleerd.",
                                                                               LogLevelConstant.Warn)
                                                              }, 2);

            Assert.AreEqual(ActivityState.Canceled, activity.State);
            storeProject.Received(1).StageProject(project);
            storeProject.DidNotReceive().SaveProjectAs(filePath);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void GivenActivitySavingStagedProject_WhenCancelling_ThenProjectSavedWithAdditionalLogMessage(bool saveExistingProject)
        {
            // Given
            const string filePath = "A";
            var project = Substitute.For<IProject>();
            var projectOwner = Substitute.For<IProjectOwner>();
            var storeProject = Substitute.For<IStoreProject>();
            storeProject.HasStagedProject.Returns(true);

            var calledCancel = false;
            var activity = new SaveProjectActivity(project, filePath, saveExistingProject, storeProject, projectOwner);
            activity.ProgressChanged += (sender, args) =>
            {
                if (calledCancel)
                {
                    activity.Cancel();
                    calledCancel = true;
                }
            };

            // When
            Action call = () =>
            {
                activity.Run(); // Cancel called mid-progress but beyond 'point of no return'
                activity.LogState();
                activity.Finish();
            };

            // Then
            string prefix = saveExistingProject ? "bestaand " : "";
            TestHelper.AssertLogMessagesWithLevelAreGenerated(call,
                                                              new[]
                                                              {
                                                                  Tuple.Create($"Opslaan van {prefix}project is gestart.",
                                                                               LogLevelConstant.Info),
                                                                  Tuple.Create($"Opslaan van {prefix}project is gelukt.",
                                                                               LogLevelConstant.Info)
                                                              }, 2);

            Assert.AreEqual(ActivityState.Finished, activity.State);
            storeProject.Received(1).SaveProjectAs(filePath);
            if (!saveExistingProject)
            {
                projectOwner.Received(1).SetProject(project, filePath);
            }
            else
            {
                projectOwner.DidNotReceive().SetProject(project, filePath);
            }
        }

        private static IEnumerable<TestCaseData> GetExceptions()
        {
            const string exceptionMessage = "I am an error message";

            yield return new TestCaseData(new ArgumentException(exceptionMessage), exceptionMessage);
            yield return new TestCaseData(new CouldNotConnectException(exceptionMessage), exceptionMessage);
            yield return new TestCaseData(new StorageValidationException(exceptionMessage), exceptionMessage);
        }
    }
}