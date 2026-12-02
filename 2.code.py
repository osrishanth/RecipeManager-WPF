events = {
    "E101": ["Coding Hackathon", 50],
    "E102": ["Robotics Workshop", 30],
    "E103": ["AI & Data Science Seminar", 100],
    "E104": ["UI/UX Design Sprint", 25]
}

students = {}

while 1:
    print("""
1. Display Events
2. Register
3. Search Student
4. Cancel Registration
5. Event Report
6. Common Participants (E101 & E102)
7. Statistics
8. Exit""")

    op = input("Choice: ")

    if op == "1":
        for e in events:
            print(e, events[e][0], "- Seats:", events[e][1])

    elif op == "2":
        sid = input("ID: ")
        sname = input("Name: ")
        eid = input("Event ID: ").upper()

        if eid not in events:
            print("No such event")
        else:
            c = 0
            for x in students:
                if eid in students[x][1]:
                    c = c + 1

            if c >= events[eid][1]:
                print("Full")
            else:
                if sid not in students:
                    students[sid] = [sname, set()]
                
                if eid in students[sid][1]:
                    print("Already registered")
                else:
                    students[sid][1].add(eid)
                    print("Done")

    elif op == "3":
        sid = input("Enter ID: ")
        if sid in students:
            print("Name:", students[sid][0])
            print("Events:", students[sid][1] if students[sid][1] else "None")
        else:
            print("Not found")

    elif op == "4":
        sid = input("ID: ")
        eid = input("Event ID: ").upper()
        if sid in students:
            if eid in students[sid][1]:
                students[sid][1].remove(eid)
                print("Registration cancelled.")
            else:
                print("Not registered in this event")
        else:
            print("Student not found")

    elif op == "5":
        for e in events:
            c = 0
            for x in students:
                if e in students[x][1]:
                    c += 1
            print(e, events[e][0], "| Booked:", c, "| Left:", events[e][1] - c)

    elif op == "6":
        a = set()
        b = set()
        for x in students:
            if "E101" in students[x][1]:
                a.add(x)
            if "E102" in students[x][1]:
                b.add(x)
        res = a & b
        if len(res) == 0:
            print("No common students")
        else:
            for r in res:
                print(r, students[r][0])

    elif op == "7":
        n = 0
        for x in students:
            n += len(students[x][1])
        print("Students:", len(students))
        print("Registrations:", n)

    elif op == "8":
        break
    else:
        print("Invalid")
        